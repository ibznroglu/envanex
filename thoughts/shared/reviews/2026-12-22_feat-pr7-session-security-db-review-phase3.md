Verdict: DB_APPROVED
Reviewer: db-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 3
Range: 4bc52490f27596246b1c2e7ee3ae311572e712e3..2271cd4ddda2fb61981dedf366001f9e557915b7
Head: 2271cd4ddda2fb61981dedf366001f9e557915b7

## Findings

### What I read, and how to read the citations

- **Read in full:** RevalidatingIdentityAuthenticationStateProvider.cs ("provider"), SessionVerdictService.cs,
  SessionStateReader.cs, SessionTimes.cs, EnvanexSessionOptions(Guard).cs, SessionCookieValidator.cs, Program.cs,
  appsettings.json, IdentityDbContextOptionsExtensions.cs, `.git/p3-r1/src.diff` and the phase 2 db-review. Also the
  three DBR-1 inputs under `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/`, at the caller's SHA-256s.
- **Read in part:** the plan (:286-291, :460-462, :670-751, :843-889, :946-1108, :1510-1561, :1786-1800, :2205-2567);
  CircuitSessionRevalidationTests.cs ("tests"; :100-238, :345-660, :855-932, :1722-1800); the advisor record :77-99;
  DependencyInjection.cs:28-39.
- **Searched:** grep over src finds no retry strategy, command timeout, pooled context, interceptor, split query, lazy
  loading or CircuitOptions. There is no `db/` file.
- **Citations:**
  - file:line is the file at 2271cd4, which the caller reports clean;
  - `src.diff:N` is a line of `.git/p3-r1/src.diff`, and `phase 2 :N` is a line of the phase 2 db-review;
  - a bare `:N` continues the file named last in its bullet or table cell, and is the provider when no file is named;
  - "old" is the removed `RevalidatingServerAuthenticationStateProvider` subclass.
- **Limits:** I had no shell, so every runtime claim is UNVERIFIED, and the commits, blobs and hashes are the caller's.
  No secret, stamp or connection string is quoted.

### What Phase 3 changes for the database

- **No query, schema, migration, transaction or write.** src.diff touches three src files: the Infrastructure csproj
  (a464ee3, reviewed on its own), the provider, and a comment at Program.cs:52-53.
- **The old read.** `UserManager.GetUserAsync` and `GetSecurityStampAsync`, run in the provider's own scope. The token
  was checked once, before the read (src.diff:356-366, :492-493). The read came a full 30 min after every set
  (src.diff:126; advisor record :78-83).
- **The new read.** provider :456-457 → `CheckAsync` → `ReadInOwnScopeAsync` → `SessionStateReader.ReadAsync`
  (SessionVerdictService.cs:151, :244-262). This is the cookie path's call (SessionCookieValidator.cs:79). The old
  read's commands were never measured, so I make no per-read cost comparison.

### 1. How often one circuit reads

The run (provider :426-494) anchors at the principal's `ValidatedAt` (:434) and waits until `a + I` (:441, :453). It
then checks with `latestVerdictAt = a + I + δ` (:456-457). After an applied Valid it re-anchors at the check's floored
start (:463, :471; SessionVerdictService.cs:97-98). The values are I = 15 min, δ = 15 s and L = 12 h
(appsettings.json:30-33), and the guard requires δ < I (EnvanexSessionOptionsGuard.cs:27). Every case cited is
pending /gate.

| Case | Now, by reading | Old | Pinned by |
|---|---|---|---|
| Connected, steady | One read per I, whether the circuit is active or idle. The next due time is ⌊t_c⌋ + I, so a slow read never stretches the period. Only a wake late or early by whole seconds moves it | One per 30 min (H17, plan:289) | tests:349-405 |
| First read after a set | At V + I, which is 0 to I after the set. A hub principal has just passed the cookie path (plan:2337-2338) | 30 min after the set | tests:209-238, :451-480 |
| Overdue principal | One read at once (:502-504), with ApplyBefore V + I + δ, less than δ away. At or past V + I + δ the state goes anonymous with no read (:262-266) | 30 min after the set | tests:524-563, :565-617 |
| Reconnect | The new run anchors at the new principal's V (:295, :434), and the old wait or read is cancelled (:286-287, :303-307). The reconnect's own HTTP pass renews a due cookie first, so the set reads nothing at once | A fresh 30 min each time, so a circuit set more often than that never reads | tests:408-448 |
| Repeated sets during one check | Each set of an overdue principal reads at once and cancels the previous read's token. All share ApplyBefore V + I + δ, and a later set reads nothing (B8, plan:2389) | None: each set restarted the wait, and the read in flight went on without a token | tests:655-660, :1722-1800 (3 sets, 3 reads) |
| Left open to the cap | Reads while a + I < cap: 47 from V = S if every wake is on time, because 48 due times fit in 12 h and the last falls on the cap. At the cap it signs out without a read (:443-450) | About 24 per 12 h, with no cap, so no limit on the total | tests:619-652 |

**Acceptable at the demo scale: yes.** The doubled steady rate is H17's accepted cost (plan:288-291). The cap bounds a
circuit's total, which the old class did not. A set reads at once only inside the 15-s overdue window, and each read is
one statement (point 4).

### 2. How many reads can fall at one moment

- **Several circuits on one cookie.** Each circuit has its own scoped provider (Program.cs:55) and run, and all are
  anchored at the cookie's V. So k circuits read together at V + I, and stay in step after that (DBR-6). The old class
  anchored each circuit at its own set (plan:964).
- **The cookie path beside them.** The two paths share nothing (H8), and a circuit check renews no cookie. So the jar's
  next HTTP pass at or after V + I reads as well (SessionCookieValidator.cs:71-79). That gives k circuit reads plus the
  jar's k_cookie due passes (phase 2: normally 1, about 5 for one page). They all read one user's rows under
  compatible shared locks or none (phase 2 :249-252), and each holds a pooled connection only while its query runs.
- **After a restart** (my reading of the framework, UNVERIFIED). Circuits die with the process. Clients come back
  through HTTP requests, whose cookie passes read and renew the due cookies (phase 2's burst). The new circuits' sets
  then carry fresh or not-yet-due principals, so they read nothing at once. The circuits renewed in the storm recur
  every I, spread as the storm was, in whole seconds (DBR-6). The old class put every new circuit at storm + 30 min.
- **Slow store.** Each check holds one read for the store's latency, and the period does not stretch. Concurrent
  circuit reads are about the due checks per second times the latency, or the size of a DBR-6 cluster.
- **Store down or hung.** Each circuit that falls due during the outage reads once, waits at most until a + I + δ, and
  signs out (SessionVerdictService.cs:178-194; provider :466-469). There is no retry, and an anonymous state starts no
  run (:281-283), so an outage is not multiplied. The cookie reads that follow are phase 2's bounded burst.
- **Pool.** Phase 2's findings stand (phase 2 :107-123; DBR-5): one shared pool, one connection per read for its query.
- **Deadline.** This changes.
  - Old: the read took no token after it started (src.diff:356-357), so only the store or SqlClient's timeouts ended
    its wait (phase 2 :402-406).
  - Now: min(a + I + δ, cap) (SessionVerdictService.cs:108-111). That is never more than δ after the due time, and
    shorter for a late start. A start at or past it makes no read (:118-122).
- **Limiter.** These reads are timer-driven, not requests. The global limiter (Program.cs:101-109, :169) counts the
  HTTP requests that open a `/_blazor` connection. It counts neither an open circuit's reads nor hub messages on an open
  WebSocket (DBR-7). The steady rate is the number of open circuits divided by 900 s.

**Acceptable at the demo scale: yes.** The plan states no circuit count (phase 2 :184-187). Fifty circuits make about one
read every 18 s, and a five-tab cluster makes five cheap reads in one second. H17's measurement covers the real host.

### 3. One read per generation, the superseded token, and the abandoned read (B8)

- **One read per generation.** A run is created only in a set's lock, with that set's generation (:289, :291-296). The
  loop awaits each check (:456) and loops only after an applied Valid (:466-471). By then the read task has completed,
  including its scope's disposal (SessionVerdictService.cs:157, :252-261). Every other outcome ends the run.
- **A superseded read's token.** The run's token is linked into the read's token (SessionVerdictService.cs:139). A
  superseding set takes the source in its lock (provider :286-287) and cancels it after the lock, before it starts its
  own run (:303-310). So the old token is cancelled before any new read starts. Dispose does the same (:140-152), and
  the deadline source fires at ApplyBefore (SessionVerdictService.cs:127-134). Pinned by tests:857, :897 and :1283.
- **What an abandoned read holds.**
  - Its own scope, with the reader and a non-pooled EnvanexIdentityDbContext (SessionVerdictService.cs:252-253;
    IdentityInfrastructureExtensions.cs:60; DependencyInjection.cs:34-35).
  - A pooled connection while it opens or runs its command.
  - One server request with no open transaction. It takes shared locks only as it reads, under locking READ COMMITTED,
    or waits behind a writer (DBR-2).
  - The deadline timer, the linked registration on the run's token (plan:2406-2407), and a fault observer
    (SessionVerdictService.cs:163, :233-238).
- **Release order.** The scope is disposed at the end of the try (SessionVerdictService.cs:252-255), before the finally
  disposes the two sources (:257-261). So the context and the connection are already gone by the step B8 leaves
  UNVERIFIED, the removal of that registration after the run's source is disposed (plan:2407-2412). That step cannot
  hold a connection.
- **When it ends.** At best-effort cancellation, or else at SqlClient's Connect Timeout or Command Timeout (phase 2
  :402-406; the deployed values are UNVERIFIED). Phase 3 changes neither, and the old read could not be cancelled at all.
- **B8's three reads for three sets** need overdue sets. These are rare, because the hub sets a principal that has just
  passed the cookie path. DBR-7 is the exception.

**Acceptable at the demo scale: yes.**

### 4. The measured call is the call this path makes, and what H41 leaves open

- **The call.** provider :456-457 → `CheckAsync` → `ReadInOwnScopeAsync` (SessionVerdictService.cs:151) → the scope's
  `ISessionStateReader` (SessionVerdictService.cs:253) → `ReadAsync(userId, readToken)` (SessionVerdictService.cs:255).
  The reader is registered as `SessionStateReader` (IdentityInfrastructureExtensions.cs:60). This is the method DBR-1
  measured. The cases substitute a controllable reader, so they count reader calls, not commands.
- **The reader is unchanged.** src.diff has no hunk for SessionStateReader.cs, SessionVerdictService.cs, the
  registrations or the context's options. plan:1055-1056 records the reader at blob 1c351241 at 9f4e3a1. That the blob
  is the same at HEAD is the caller's statement.
- **The SQL, by reading.** The app's context sets only the migrations history table
  (IdentityDbContextOptionsExtensions.cs:21-25). So the read is the one recorded: one sp_executesql RPC
  (process-1/facts.txt:111-113), declaring @userId as uniqueidentifier (process-2/facts.txt:241), with TOP(1) by key and
  the role join (:130-142).
- **The plan at 9f4e3a1 (plan-1.sqlplan).**
  - One SELECT, with Clustered Index Seeks joined by Nested Loops: PK_AspNetUsers (NodeId 2: 1 row, 1 execution),
    PK_AspNetUserRoles by UserId (NodeId 6: 2 rows, 1 execution), and PK_AspNetRoles (NodeId 7: 2 rows over 2
    executions).
  - No Key Lookup and no Warnings. DOP 1, GrantedMemory 0, StatementSubTreeCost 0.00986478, ElapsedTime 0 and CpuTime 0.
  - QueryHash 0xA250BEE95468E339, as at 27c0088 (phase 2 :151).
  - process-1/facts.txt:159-164 is INVALID and process-2/facts.txt:275-278 is VALID with one counted command. They are
    kept apart (H40).
- **What H41 leaves open.**
  - Frequency and concurrency (H22, H43). This review judges them by reading.
  - The real environment (H44): the server, compatibility level, size, statistics, network and the deployed connection
    string.
  - Isolation (DBR-2).
  - Plan reuse across user ids. The plan was compiled for the measured id.
  - Envanex.Web's resolved graph. H41's versions are those of Envanex.IntegrationTests at 9f4e3a1 (plan:1093-1102), and
    any package change after that commit is outside it too.
  - The app path's latency. process-1/facts.txt:65 and :67 bracket one call by the harness (phase 2 :542-543).
  - When an abandoned read ends (C6).

**Acceptable: yes.** Within H41's scope, the measured call is this path's call.

### 5. Checklist

- **Schema and types:** not applicable. There is no entity, configuration, migration or `db/` change, so no money,
  quantity, RowVersion, unique, FK or nullability change.
- **Immutability:** not applicable. The path only reads, and touches no StockMovement or append-only table.
- **Migrations:** not applicable. There are none in the range.
- **Queries and indexes:** there is no new query, and the three primary keys cover the existing one (point 4). There is
  no N+1, and no `IQueryable` escapes (SessionStateReader.cs:42). `AsNoTracking` is present (:28), where the removed
  UserManager path tracked the user. No `DataSourceLoader` is involved.
- **Transactions:** not applicable. The read is autocommit and there is no outbox. No I/O runs under the provider's lock:
  the read starts after the lock (:300-310), and `CheckLocally` is pure (SessionVerdictService.cs:58-72).

### Observations (no change required)

**DBR-6. Circuits that share an anchor stay in step. Info.**
- A Valid re-anchors at ⌊t_c⌋ (provider :463, :471; SessionVerdictService.cs:98). When the wake is under a second late,
  that is the due second itself.
- So circuits with one anchor read in the same second every I, for life. Examples are the tabs on one cookie, and the
  circuits renewed in one second of a restart's storm.
- At the demo scale this is a few reads per second, once every 15 min. Spreading them is the human's design choice, and
  the bound (B9) allows only earlier checks.
- UNVERIFIED: the wake latency of `TimeProvider.System`'s timers. EF Core's EventId 20101 log for several circuits on one
  cookie over two intervals settles it.

**DBR-7. Reads driven by repeated sets in the overdue window pass no limiter. Info, and an input to 7b and 7c.**
- An overdue set reads at once (:453-457). Each further set in [V + I, V + I + δ) starts another read and cancels the
  previous token (:303-310; tests:1722-1800 pins 3 for 3). The old class read nothing on a set.
- A hub call is a message on an open WebSocket, and no HTTP limiter sees it. By my UNVERIFIED reading, a connection's
  user is the user of the request that opened it.
- So a client that connects before V + I and repeats the set after it would choose how many reads fall in that 15-s
  window, once per connection. Where cancellation does not take effect, it would also choose how many stay outstanding
  (DBR-5).
- UNVERIFIED: whether the hub accepts a repeated ConnectCircuit or ResumeCircuit on one connection (advisor record
  :94-99). ComponentHub.cs and CircuitRegistry.cs at the shipped version, or 7b's live test, settle it.
- Together with DBR-4, this belongs in 7c's inputs on hub-message limits. Routing it is the human's decision.

**DBR-8. A page's static render also starts a run. Info.**
- B2 treats every writer alike, and plan:1794-1795 names "the page's run".
- That run reads only if the request is still open at V + I. The request scope's disposal cancels it (:136-153).
- So it adds at most one read per such request.

### UNVERIFIED claims, and what settles each

- **The counts the cases pin** (0, 1, 1, 3 and 0 reads, and the token cancellations): the tester's /gate.
- **The reader blob at HEAD:** `git rev-parse 2271cd4:src/Envanex.Infrastructure/Identity/SessionStateReader.cs`
  prints 1c351241bc176a2f4714d43a89d70b97d0216bdb.
- **The package inputs since 9f4e3a1:**
  `git diff --name-only 9f4e3a1 2271cd4 -- Directory.Packages.props global.json '*.csproj' '*.props'` prints nothing.
- **The app path's SQL:** EventId 20101 for one circuit check on the app host, normalized and hashed as condition 6
  does (process-2/facts.txt:203).
- **Envanex.Web's graph:**
  `dotnet package list --project src/Envanex.Web/Envanex.Web.csproj --include-transitive --no-restore`.
- **When an abandoned read ends:** C6's own steps (plan:1536-1542).
- **DBR-2:** `SELECT is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()` on the target.
- **Capacity:** H17's measurement on the real host.
- **DBR-6 and DBR-7:** as named in each observation.

## Required changes

None.

- **What Phase 3 does.** It adds no query, schema, migration, transaction or write. It moves the circuit onto Phase 1's
  measured read and changes its frequency:
  - one read per 15 min for each connected circuit;
  - an immediate read only for an overdue principal;
  - about 47 reads before the cap;
  - one read per circuit during an outage;
  - a wait of at most δ after each due time.

  By reading, this is acceptable at the demo scale.
- **Re-run rule.** If the code re-review asks for a change under src/, this review runs again on that commit (H48, point
  3). If /gate shows a different read count, it runs again as -r1.
- **Deploy.** DBR-2 stays open. This review approves no deploy and loosens no deploy gate, #16 included.
