using WingsToLight.Core.Network;
using System.Text;

static void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
}
static byte[] Payload(string value) => Encoding.UTF8.GetBytes(value);
var store = new MemoryStore();
var gate = new SessionBarrier(store);
var stamp = gate.InstallVerifiedBinding("uid-a", 1);
Check(!gate.TryStart("tutorial.feed", Payload("{}")), "offline/new binding must not write");
Check(gate.AcceptRead(stamp, 1, 8, true), "bootstrap read");
Check(!gate.TryStart("dragon.feed", Payload("{}")), "unsupported endpoint remains off");
var bytes = Payload("{\"dragon_id\":\"d1\"}");
Check(gate.TryStart("tutorial.feed", bytes), "persist before dispatch");
bytes[0] = 0;
Check(store.Load("uid-a") != null && !gate.CanStart, "one pending command");
Check(gate.TryDispatch(out var first), "first dispatch");
Check(!gate.TryDispatch(out _), "single inflight");
Check(!gate.TryStart("tutorial.complete", Payload("{}")), "no duplicate tap");
Check(first.Command.CopyPayload()[0] == (byte)'{', "immutable payload");
var copy = first.Command.CopyPayload(); copy[0] = 0;
Check(first.Command.CopyPayload()[0] == (byte)'{', "immutable payload getter");
Check(gate.TransportUnknown(first), "timeout not rejection");
Check(!gate.TryDispatch(out _), "no retry until fresh read");
Check(!gate.AcceptRead(stamp, 1, 9, true), "old generation rejected");
Check(!gate.AcceptTerminal(first, first.Command.RequestId, 9), "late receipt rejected");
Check(gate.AcceptRead(gate.Stamp, 1, 9, false), "syncing read");
Check(!gate.TryDispatch(out _), "syncing blocks retries");
Check(gate.AcceptRead(gate.Stamp, 1, 9, true), "ready read");
Check(gate.TryDispatch(out var retry), "retry");
Check(retry.Command.RequestId == first.Command.RequestId && retry.Command.ExpectedRevision == 8, "exact ID/revision");
Check(!gate.AcceptTerminal(first, first.Command.RequestId, 9), "old attempt fenced");
Check(!gate.AcceptTerminal(retry, Guid.NewGuid().ToString("D"), 9), "wrong receipt identity");
var previous = gate.Stamp;
Check(gate.AcceptTerminal(retry, retry.Command.RequestId, 9), "terminal receipt");
Check(gate.HasPending && !gate.CanStart, "retain until coherent read");
Check(!gate.AcceptRead(previous, 1, 9, true), "old read can't clear pending");
Check(!gate.AcceptRead(gate.Stamp, 1, 8, true), "revision regression");
Check(gate.AcceptRead(gate.Stamp, 1, 9, true), "new read");
Check(gate.CanStart && store.Load("uid-a") == null, "durable deletion after read");
Check(gate.TryStart("tutorial.complete", Payload("{}")), "new mutation after reconciliation");
Check(gate.TryDispatch(out var old), "pending second command");
gate.SignOut();
var b = gate.InstallVerifiedBinding("uid-b", 1);
Check(!gate.HasPending && store.Load("uid-a") != null, "account separation");
Check(!gate.AcceptTerminal(old, old.Command.RequestId, 10), "old UID callback rejected");
Check(gate.AcceptRead(b, 1, 0, true), "other account read");
var restarted = new SessionBarrier(store);
var newer = restarted.InstallVerifiedBinding("uid-a", 2);
Check(restarted.HasPending && !restarted.CanStart, "process restart recovers pending");
Check(restarted.AcceptRead(newer, 2, 10, true), "explicit takeover read with new config");
Check(restarted.TryDispatch(out var after), "exact retry after takeover");
Check(after.Binding.Epoch == 2 && after.Command.ConfigVersion == 1 &&
    after.Command.ExpectedRevision == old.Command.ExpectedRevision &&
    after.Command.RequestId == old.Command.RequestId, "only transport epoch changes");
Check(!restarted.AcceptTerminal(old, old.Command.RequestId, 10), "old binding callback");
Check(restarted.AcceptTerminal(after, after.Command.RequestId, 10), "terminal after takeover");
store.FailDelete = true;
Check(restarted.AcceptRead(restarted.Stamp, 2, 10, true), "read with failing deletion");
Check(restarted.StorageBlocked && restarted.HasPending && !restarted.CanStart, "deletion failure fail closed");
store.FailDelete = false;
store.FailSave = true;
var failing = new SessionBarrier(store);
var c = failing.InstallVerifiedBinding("uid-c", 1);
Check(failing.AcceptRead(c, 1, 0, true), "read c");
Check(!failing.TryStart("tutorial.complete", Payload("{}")) && failing.StorageBlocked, "save failure blocks");
store.FailLoad = true;
var broken = new SessionBarrier(store);
var d = broken.InstallVerifiedBinding("uid-d", 1);
Check(broken.AcceptRead(d, 1, 0, true) && !broken.CanStart && broken.StorageBlocked, "load failure blocks");
// Two fresh instances can otherwise have identical counters and share the
// same pending object through a process-local store.
var shared = new MemoryStore();
var retired = new SessionBarrier(shared);
var retiredStamp = retired.InstallVerifiedBinding("same-uid", 1);
Check(retired.AcceptRead(retiredStamp, 1, 0, true), "retired bootstrap");
Check(retired.TryStart("tutorial.complete", Payload("{}")), "retired save");
Check(retired.TryDispatch(out var retiredTicket), "retired dispatch");
var replacement = new SessionBarrier(shared);
var replacementStamp = replacement.InstallVerifiedBinding("same-uid", 1);
Check(!replacement.AcceptRead(retiredStamp, 1, 0, true), "foreign instance read");
Check(!replacement.AcceptRead(default, 1, 0, true), "default stamp");
Check(replacement.AcceptRead(replacementStamp, 1, 0, true), "replacement bootstrap");
Check(replacement.TryDispatch(out var replacementTicket), "replacement dispatch");
Check(ReferenceEquals(retiredTicket.Command, replacementTicket.Command) &&
    retiredTicket.Attempt == replacementTicket.Attempt &&
    retiredStamp.Generation == replacementStamp.Generation, "collision preconditions");
Check(!replacement.TransportUnknown(retiredTicket), "foreign timeout");
Check(!replacement.AcceptTerminal(retiredTicket, retiredTicket.Command.RequestId, 1), "foreign receipt");
Check(replacement.AcceptTerminal(replacementTicket, replacementTicket.Command.RequestId, 1), "own receipt");
Check(replacement.AcceptRead(replacement.Stamp, 1, 1, true) && replacement.CanStart, "own reconciliation");
// Rebinding an authenticated UID does not permit an older read, even
// when the transport epoch or configuration changes.
var rebindStore = new MemoryStore();
var rebind = new SessionBarrier(rebindStore);
var r1 = rebind.InstallVerifiedBinding("uid-r", 1);
Check(rebind.AcceptRead(r1, 1, 12, true), "known account revision");
var r2 = rebind.InstallVerifiedBinding("uid-r", 1);
Check(!rebind.CanStart && rebind.Revision == 12, "refresh retains floor but blocks writes");
Check(!rebind.AcceptRead(r1, 1, 13, true), "previous generation rejected");
Check(!rebind.AcceptRead(r2, 1, 11, true) && !rebind.CanStart, "stale refresh read rejected");
var r3 = rebind.InstallVerifiedBinding("uid-r", 2);
Check(!rebind.AcceptRead(r3, 2, 11, true), "takeover cannot roll back revision");
Check(rebind.AcceptRead(r3, 2, 12, true) && rebind.CanStart, "same revision is valid");
Check(rebind.TryStart("tutorial.feed", Payload("{}")), "persist at revision twelve");
Check(rebind.TryDispatch(out var pending), "dispatch before restart");
var recovery = new SessionBarrier(rebindStore);
var r4 = recovery.InstallVerifiedBinding("uid-r", 3);
Check(recovery.Revision == 12 && !recovery.CanStart, "pending revision floor recovered");
Check(!recovery.AcceptRead(r4, 2, 10, true) && !recovery.TryDispatch(out _), "stale read cannot unlock retry");
Check(!recovery.AcceptRead(r4, 2, 11, false), "stale syncing read also rejected");
Check(recovery.AcceptRead(r4, 3, 13, false) && !recovery.TryDispatch(out _), "syncing stays blocked");
Check(recovery.AcceptRead(r4, 3, 13, true), "fresh ready read");
Check(recovery.TryDispatch(out var recovered), "fresh read enables retry");
Check(recovered.Command.RequestId == pending.Command.RequestId &&
    recovered.Command.ExpectedRevision == 12 && recovered.Command.ConfigVersion == 2 &&
    recovered.Binding.Epoch == 3, "original identity preserved");
recovery.SignOut();
var other = recovery.InstallVerifiedBinding("uid-other", 1);
Check(recovery.Revision == -1 && recovery.AcceptRead(other, 1, 0, true), "no cross-account revision floor");
var back = recovery.InstallVerifiedBinding("uid-r", 4);
Check(recovery.Revision == 12 && !recovery.AcceptRead(back, 3, 11, true), "returning UID recovers durable floor");
// A known terminal receipt survives a same-account transport rebind.
// A fresh authoritative read must catch up before any new mutation.
var terminalStore = new MemoryStore();
var terminalGate = new SessionBarrier(terminalStore);
var t1 = terminalGate.InstallVerifiedBinding("uid-t", 1);
Check(terminalGate.AcceptRead(t1, 1, 5, true), "terminal baseline");
Check(terminalGate.TryStart("tutorial.feed", Payload("{}")), "terminal command saved");
Check(terminalGate.TryDispatch(out var terminalTicket), "terminal dispatch");
Check(terminalGate.AcceptTerminal(terminalTicket, terminalTicket.Command.RequestId, 6), "known terminal");
terminalStore.FailLoad = true;
var t2 = terminalGate.InstallVerifiedBinding("uid-t", 2);
Check(terminalGate.StorageBlocked && terminalGate.Revision == 6, "receipt floor survives failed load");
Check(terminalGate.AcceptRead(t2, 1, 6, true) && !terminalGate.CanStart &&
    terminalStore.RowsCount == 1, "blocked storage must not delete pending");
terminalStore.FailLoad = false;
var t3 = terminalGate.InstallVerifiedBinding("uid-t", 2);
Check(!terminalGate.AcceptRead(t3, 1, 5, true), "pre-commit snapshot rejected");
Check(terminalGate.AcceptRead(t3, 1, 6, false) && !terminalGate.TryDispatch(out _), "no resend of known terminal");
Check(terminalGate.HasPending && terminalStore.RowsCount == 1, "syncing cannot delete");
Check(terminalGate.AcceptRead(t3, 1, 6, true) && terminalGate.CanStart &&
    terminalStore.RowsCount == 0, "ready checkpoint reconciles without resend");
// A delete may finish durably but throw before acknowledgement.
Check(terminalGate.TryStart("tutorial.complete", Payload("{}")), "second terminal command");
Check(terminalGate.TryDispatch(out var deleteTicket), "second terminal dispatch");
Check(terminalGate.AcceptTerminal(deleteTicket, deleteTicket.Command.RequestId, 7), "second terminal receipt");
terminalStore.ThrowAfterDelete = true;
Check(terminalGate.AcceptRead(terminalGate.Stamp, 1, 7, true) && terminalGate.StorageBlocked &&
    terminalStore.RowsCount == 0, "ambiguous deletion remains blocked");
terminalStore.ThrowAfterDelete = false;
var t4 = terminalGate.InstallVerifiedBinding("uid-t", 3);
Check(!terminalGate.AcceptRead(t4, 1, 6, true), "absence cannot lower terminal floor");
Check(terminalGate.AcceptRead(t4, 1, 7, true) && terminalGate.CanStart && !terminalGate.HasPending, "recover confirmed absence");
var t5 = terminalGate.InstallVerifiedBinding("different-uid", 1);
Check(terminalGate.AcceptRead(t5, 1, 0, true) && terminalGate.CanStart, "terminal floor isolated by UID");
Console.WriteLine("PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures");

sealed class MemoryStore : IPendingCommandStore
{
    readonly Dictionary<string, PendingCommand> rows = new();
    public bool FailLoad, FailSave, FailDelete, ThrowAfterDelete;
    public int RowsCount => rows.Count;
    public PendingCommand Load(string uid)
    { if (FailLoad) throw new IOException(); return rows.TryGetValue(uid, out var row) ? row : null; }
    public void Save(PendingCommand command)
    { if (FailSave) throw new IOException(); rows.Add(command.Uid, command); }
    public void Delete(string uid, string requestId)
    {
        if (FailDelete) throw new IOException();
        if (!rows.TryGetValue(uid, out var row) || row.RequestId != requestId) throw new IOException();
        rows.Remove(uid);
        if (ThrowAfterDelete) throw new IOException();
    }
}
