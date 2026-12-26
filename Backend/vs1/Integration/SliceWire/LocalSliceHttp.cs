using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WingsToLight.Core.Network;

namespace WingsToLight.Integration.SliceWire;

// Local fixture only, not production TLS/auth/provider configuration.
// Caller owns the verified UID binding and main-thread callback fencing.
// No automatic retries: ambiguous transport outcomes preserve pending identity.
public sealed class LocalSliceHttp : IDisposable
{
    readonly HttpClient client;
    readonly Uri origin;
    readonly SliceCodec codec;
    public LocalSliceHttp(Uri origin,SliceCodec codec)
    {
        if(origin==null||!origin.IsAbsoluteUri||origin.Scheme!="http"||origin.Host!="127.0.0.1"||
            origin.AbsolutePath!="/"||origin.UserInfo!=""||origin.Query!=""||origin.Fragment!="")throw new ArgumentException("Loopback origin required");
        this.origin=origin;this.codec=codec??throw new ArgumentNullException(nameof(codec));
        client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(30)};
    }
    public Task<JsonElement> Send(string endpoint,byte[] raw,string accessToken,CancellationToken cancellation=default)
        =>SendCore(endpoint,raw,accessToken,false,cancellation);
    internal Task<JsonElement> SendBattleFixture(byte[] raw,string accessToken,CancellationToken cancellation=default)
        =>SendCore("battle.resolve",raw,accessToken,true,cancellation);
    internal Task<JsonElement> SendBuildFixture(byte[] raw,string accessToken,CancellationToken cancellation=default)
        =>SendCore("building.create",raw,accessToken,true,cancellation);
    internal Task<JsonElement> SendQuestFixture(byte[] raw,string accessToken,CancellationToken cancellation=default)
        =>SendCore("quest.claim",raw,accessToken,true,cancellation);
    internal Task<JsonElement> SendInventoryFixture(string endpoint,byte[] raw,string accessToken,CancellationToken cancellation=default)
    {
        if(Array.IndexOf(SliceCodec.InventoryFixtureEndpoints,endpoint)<0)throw new ArgumentException("Unsupported inventory fixture");
        return SendCore(endpoint,raw,accessToken,true,cancellation);
    }
    async Task<JsonElement> SendCore(string endpoint,byte[] raw,string accessToken,bool fixtureAction,CancellationToken cancellation)
    {
        // Freeze the caller-owned buffer before validation and asynchronous transport.
        if(raw==null||raw.Length>SliceCodec.MaxBytes)throw new ArgumentException("Invalid request size");
        var body=(byte[])raw.Clone();
        _=fixtureAction?codec.FixtureAction(endpoint,"request",body):codec.Request(endpoint,body);
        if(string.IsNullOrEmpty(accessToken)||accessToken.Length>32768||
            !System.Text.RegularExpressions.Regex.IsMatch(accessToken,@"\A[-_.A-Za-z0-9]+\z"))throw new ArgumentException("Invalid bearer token");
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        using var request=new HttpRequestMessage(HttpMethod.Post,new Uri(origin,endpoint));
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",accessToken);
        request.Content=new ByteArrayContent(body);
        request.Content.Headers.ContentType=new MediaTypeHeaderValue("application/json");
        using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,deadline.Token).ConfigureAwait(false);
        // Non-2xx fixture transport errors are not terminal receipts.
        if(!response.IsSuccessStatusCode)throw new HttpRequestException("Local fixture transport status",null,response.StatusCode);
        if(response.Content.Headers.ContentType?.MediaType!="application/json"||
            response.Content.Headers.ContentLength>SliceCodec.MaxBytes)throw new FormatException("Invalid response media/size");
        using var stream=await response.Content.ReadAsStreamAsync(deadline.Token).ConfigureAwait(false);
        using var output=new MemoryStream();
        var buffer=new byte[8192];
        int n;
        while((n=await stream.ReadAsync(buffer.AsMemory(),deadline.Token).ConfigureAwait(false))!=0)
        {
            if(output.Length+n>SliceCodec.MaxBytes)throw new FormatException("Response too large");
            output.Write(buffer,0,n);
        }
        return fixtureAction?codec.FixtureAction(endpoint,"response",output.ToArray()):codec.Response(endpoint,output.ToArray());
    }
    public async Task<JsonElement> SendMutation(DispatchTicket ticket,string accessToken,CancellationToken cancellation=default)
    {
        var r=await Send(ticket.Command.Endpoint,codec.Mutation(ticket),accessToken,cancellation).ConfigureAwait(false);
        if(r.GetProperty("request_id").GetString()!=ticket.Command.RequestId)throw new FormatException("Receipt identity mismatch");
        return r;
    }
    public void Dispose()=>client.Dispose();
}
