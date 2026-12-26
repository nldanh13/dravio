using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace WingsToLight.Integration.SliceWire;

// Disposable Auth adapter only; no provider activation, persisted session,
// refresh flow or production TLS configuration. Backend must still verify
// every access token and auth.sessions binding on each request.
public sealed class LocalPasswordAuth : IDisposable
{
    readonly HttpClient client;
    readonly Uri origin;
    readonly string publicKey;
    public sealed class VerifiedLogin
    {
        internal VerifiedLogin(string uid,string token){Uid=uid;AccessToken=token;}
        public string Uid {get;}
        public string AccessToken {get;}
    }
    static FormatException Invalid()=>new("Invalid local Auth response");
    static string RequiredString(JsonElement value,string key)
    {
        if(value.ValueKind!=JsonValueKind.Object)throw Invalid();
        JsonElement found=default;int count=0;
        foreach(var p in value.EnumerateObject())if(p.NameEquals(key)){found=p.Value;count++;}
        if(count!=1||found.ValueKind!=JsonValueKind.String)throw Invalid();
        return found.GetString()??throw Invalid();
    }
    static byte[] DecodePart(string part)
    {
        if(!Regex.IsMatch(part,@"\A[-_A-Za-z0-9]+\z"))throw Invalid();
        var s=part.Replace('-','+').Replace('_','/');
        return Convert.FromBase64String(s.PadRight((s.Length+3)/4*4,'='));
    }
    static bool IsPublicKey(string key)
    {
        if(string.IsNullOrEmpty(key)||key.Length>8192)return false;
        if(Regex.IsMatch(key,@"\Asb_publishable_[A-Za-z0-9_-]+\z"))return true;
        // Legacy anon JWT accepted only as configured key (not identity).
        // Never accept a service_role/secret key or send it to Auth.
        try{
            var parts=key.Split('.');
            if(parts.Length!=3||!Regex.IsMatch(key,@"\A[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\z"))return false;
            using var json=JsonDocument.Parse(DecodePart(parts[1]));
            return RequiredString(json.RootElement,"role")=="anon";
        }catch(FormatException){return false;}catch(JsonException){return false;}
    }
    public LocalPasswordAuth(Uri authBase,string publicKey)
    {
        if(authBase==null||!authBase.IsAbsoluteUri||authBase.Scheme!="http"||
            (authBase.Host!="127.0.0.1"&&authBase.Host!="localhost"&&authBase.Host!="[::1]")||
            authBase.AbsolutePath!="/auth/v1"||authBase.Query!=""||authBase.Fragment!=""||authBase.UserInfo!="")
            throw new ArgumentException("Local Auth origin required");
        if(!IsPublicKey(publicKey))throw new ArgumentException("Public Auth key required");
        origin=authBase;this.publicKey=publicKey;
        client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(15)};
    }
    async Task<JsonDocument> Send(HttpMethod method,string suffix,byte[]? body,string? token,CancellationToken cancellation)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        using var request=new HttpRequestMessage(method,new Uri(origin.AbsoluteUri+suffix));
        request.Headers.Add("apikey",publicKey);
        if(token!=null)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        if(body!=null){request.Content=new ByteArrayContent(body);request.Content.Headers.ContentType=new MediaTypeHeaderValue("application/json");}
        using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,deadline.Token).ConfigureAwait(false);
        if(!response.IsSuccessStatusCode)throw new HttpRequestException("Local Auth rejected request",null,response.StatusCode);
        if(response.Content.Headers.ContentType?.MediaType!="application/json"||response.Content.Headers.ContentLength>SliceCodec.MaxBytes)throw Invalid();
        using var stream=await response.Content.ReadAsStreamAsync(deadline.Token).ConfigureAwait(false);
        using var output=new MemoryStream();
        var buffer=new byte[8192];
        try{
            int n;
            while((n=await stream.ReadAsync(buffer.AsMemory(),deadline.Token).ConfigureAwait(false))!=0){
                if(output.Length+n>SliceCodec.MaxBytes)throw Invalid();
                output.Write(buffer,0,n);
            }
            // Parse while the owned buffer is live; JsonDocument owns its copy.
            return JsonDocument.Parse(output.ToArray(),new JsonDocumentOptions{MaxDepth=64});
        }finally{
            CryptographicOperations.ZeroMemory(buffer);
            if(output.TryGetBuffer(out var data))CryptographicOperations.ZeroMemory(data.AsSpan());
        }
    }
    public async Task<VerifiedLogin> Login(string email,string password,CancellationToken cancellation=default)
    {
        if(string.IsNullOrEmpty(email)||email.Length>254||
            !Regex.IsMatch(email,@"\A(?:tutorial|csharp)-[0-9a-f-]+@example\.invalid\z")||
            string.IsNullOrEmpty(password)||password.Length>256)throw new ArgumentException("Synthetic account required");
        var body=JsonSerializer.SerializeToUtf8Bytes(new{email,password});
        string token;
        try{
            using var login=await Send(HttpMethod.Post,"/token?grant_type=password",body,null,cancellation).ConfigureAwait(false);
            token=RequiredString(login.RootElement,"access_token");
            if(token.Length>32768||!Regex.IsMatch(token,@"\A[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\z"))throw Invalid();
        }finally{CryptographicOperations.ZeroMemory(body);}
        // Trust the Auth server's /user result, not unverified JWT claims
        // or user_metadata. Game API still authorizes each command.
        using var user=await Send(HttpMethod.Get,"/user",null,token,cancellation).ConfigureAwait(false);
        var uid=RequiredString(user.RootElement,"id");
        if(!Guid.TryParseExact(uid,"D",out var id)||id.ToString("D")!=uid)throw Invalid();
        return new VerifiedLogin(uid,token);
    }
    public void Dispose()=>client.Dispose();
}
