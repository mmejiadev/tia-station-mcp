# Project status

> Living document. Update it at the end of every working session.
> Last updated: **2026-12-06**

## ▶ RESUME HERE

### `GenerateModbusLink` and `GeneratePutGet` - 2026-12-06 (roadmap 2.13), branch `work/modbus-putget`, reviewed twice, not committed

Two more generators like `GenerateTcpLink`. They are read-only: each returns SCL for WriteScl, from one description, and
touches neither TIA Portal nor a project. Both are measured end to end in PLCSIM Advanced. 
- **`GenerateModbusLink`** (name, client, server, registers): MB_CLIENT on the client PLC; MB_SERVER plus a global DB
  `<name>_Registers` on the server PLC.
  - Registers are holding registers. 'write' moves 1 to 123 per request and 'read' moves 1 to 125, from 40001 to 49999
    (V21 help, MB_CLIENT); `ModbusRegisters` checks the range end too.
  - **The server answers only the client's address** (TCON_IP_v4 passive with RemoteAddress set), not anyone who reaches
    the port.
  - REQ is level-triggered while `enable` holds, and DISCONNECT follows it. MB_DATA_PTR is the FB's own static buffer;
    a write refreshes it only while not BUSY.
  - `client` and `server` reuse `TcpLinkEndArgument`. Refusals name the role (`server.port 102 is used by the CPU
    itself...`) through new `TcpLinkEnd.Active/Passive` overloads that take it.
- **`GeneratePutGet`** (name, connectionId with its base, area): the job block `<name>_Put` or `<name>_Get` for the PLC that runs it,
  plus the partner's DB as `DATA_BLOCK DB n` with standard access.
  - In SCL source that syntax fixes the number (measured: DB n created, AutoNumber off), so the pointer
    `P#DBn.DBX0.0 DINT k` and the block cannot drift apart. WriteScl replaces a block of that number, after its backup.
  - 1 to 40 DInt per job: 160 bytes, what is guaranteed with an S7-1200 partner.
  - PUT/GET have no BUSY: `pending` runs from the edge to DONE/NDR or ERROR.
  - `#req := #enable AND NOT #pending AND NOT #req`: REQ drops for a cycle after every job, so a job that fails in its
    first cycle still gets another edge.
  - The tool description says the partner must permit PUT/GET.
- **Shared code:** `SclBlocks` (header, instance DB, error counting, array type, port text) is now used by all three
  generators.

**Measured 2026-12-06** in the lab project. The tools' output came over stdio from the built server and was written
unchanged into PLC_A (192.168.0.11) and PLC_B (.12). Both compiled with 0 errors.

Checks in each receiving PLC ran in the cycle each request completed:

| What | Checked | Wrong | Communication errors |
|---|---|---|---|
| Modbus write of 4 registers, port 505 | 2833 | 0 | 0 |
| Modbus read of 4, port 506 | 3817 | 0 | 0 |
| Modbus write of 1 register (function 6), port 507, never goes backwards | 2932 | 0 | 0 |
| PUT of 4 DInt into DB31 | 4573 | 0 | 0 |
| GET of 4 DInt from DB32 | 5780 | 0 | 0 |

The first download failed again with "Connect to module ... failed"; the full cycle worked the second time.

**Tests:** Governance **1771/1771** (`ModbusRegistersTests`, `ModbusLinkGeneratorTests`, `PutGetGeneratorTests`).

Fourteen rules were taken out again, and a test failed each time:

- the register range end and the per-direction maximum;
- mode 1 for write;
- the same address at both ends;
- the server's passive restricted end;
- the write buffer guard and the read copy;
- REQ's cycle at FALSE, and `pending` cleared on ERROR;
- the partner DB's standard access;
- the 40-DInt and DB-number limits;
- the role in refusals.

Server and test projects build with 0 warnings.

**Review (`/code-review high`), 2026-12-06: no correctness bug, five minor findings, all fixed.**

- Refusals named fields the caller never sent (`clientLocalPort`, `registers`). They now use the tool's JSON path:
  `client.port`, `server.address`, `registers.count`, `area.values`. **This also changes GenerateTcpLink's refusals**,
  from `activeLocalPort` to `active.port`.
- `TcpLinkEnd`'s role overloads refuse an empty role with ArgumentException, and the remarks name every factory.
- Suffixes, instruction names, roles and MB_MODE values are named constants now.
- `Number` lives once, as `SclBlocks.FormatNumber`.
- Tests are split one file per class: `ModbusLinkSpecificationTests`, `TcpLinkEndTests`, `PutGetAreaTests` and
  `PutGetSpecificationTests`.

Governance **1778/1778**. The empty-role check and the JSON field name were each taken out again, and tests failed.

**Second review round, 2026-12-06: one important finding and three minor ones, all fixed.**

- *Important:* GeneratePutGet took the connection ID as a decimal number, but GetPlcConnections and TIA Portal show it in
  hexadecimal. A caller passing the `100` it sees got `ID := W#16#0064`, which is the STATUS-1 fault measured on
  2026-12-04.
  - `connectionId` is now text with its base, `16#0100` or `W#16#0100`, read by the new `PlcConnectionId.ParseWithBase`.
  - A bare number is refused, and so is a JSON number (the SDK refuses that one without detail). The refused text is not
    echoed.
  - Checked over stdio. GenerateTcpLink and GenerateModbusLink keep their integer IDs: those are the caller's own choice
    for a connection the program sets up, and no tool shows them in hexadecimal.
- Some examples still used the old field names; they are corrected. The unused constant `StandardPort` is removed.
  `read`/`write`, `put`/`get` and `DONE`/`NDR` are named constants.

Governance **1799/1799**. Accepting a bare number again made four tests fail.

Lab state left behind: COMM_A and COMM_B running in PLCSIM with these blocks and earlier probes (PortProbe, P00-P13,
Probe_DB, DB30) in `C:\Users\mamem\tools\comm-lab\CommTcp`, outside the repository.
### Dependabot's 44 open alerts fixed - 2026-12-06, branch `work/dependency-security`, not committed

All 44 alerts (2 critical, 11 high) were npm packages, in three lockfiles:

- **harness:** cross-spawn and proxy-addr (the critical ones), `@modelcontextprotocol/sdk` 1.32.2, hono, `@hono/node-server`,
  body-parser, ip-address, fast-uri, qs, zod.
- **dashboard:** vite 6.4.6, zod, source-map-js.
- **platform:** zod, and esbuild 0.18 under drizzle-kit.

The C# solution has none: `dotnet list package --vulnerable --include-transitive` is clean on all seven projects.

What changed:

- **harness and dashboard:** `npm audit fix`, every package still inside its existing range. The lower bounds of the two
  direct dependencies that were vulnerable now name the patched versions: `@modelcontextprotocol/sdk` `^1.32.2` and
  vite `^6.4.6`. An older lockfile restored by mistake then no longer satisfies the manifest.
- **platform:** zod by `npm audit fix`.
  - esbuild could not be fixed that way. drizzle-kit 0.31.11, the latest stable, still depends on the deprecated
    `@esbuild-kit/esm-loader`, which pins esbuild ~0.18; npm's own fix was to downgrade drizzle-kit to 0.18.
  - Instead, `package.json` overrides esbuild inside `@esbuild-kit/core-utils` to `^0.25.4`, the range drizzle-kit itself
    uses, so it dedupes to 0.25.12.
  - **Why it is safe: drizzle-kit 0.31.11 never loads that package.** Inside drizzle-kit, only its `package.json` names
    `@esbuild-kit`; `bin.cjs` registers tsx (`ensureTsxRegistered`) and requires its own esbuild. The override removes a
    dependency that is listed but unused; it was not exercised, because nothing runs it.
  - Before upgrading drizzle-kit, check again that it does not load `@esbuild-kit/*`: core-utils was written for esbuild
    ~0.18. Remove the override when drizzle-kit 1.0 is stable.
- **platform's lockfile root** now says `engines.node >=24.0.0`, as `package.json` already did; the lockfile on main was
  stale. No new requirement.

Every installed version was checked against the patched version each alert names, not only against `npm audit`.

**Checked:**

| Project | Result |
|---|---|
| harness | typecheck and 298/298 tests |
| dashboard | typecheck, 38/38 tests, `vite build` |
| platform | typecheck and 87/87 tests against the Postgres of `docker-compose.yml` |
| drizzle-kit | `check` and `generate` ("No schema changes"); they run through tsx and esbuild 0.25.12, not the overridden package |

### Communications measured end to end, and three MCP faults they showed - 2026-12-04 (roadmap 2.13), branch `work/communications`, merged to main

**All three protocols move data between two PLCSIM Advanced controllers** (V21, PLCSIM Advanced V8, `TCPIPSingleAdapter`,
two CPU 1512C-1 PN V2.9 at 192.168.0.11 and .12, a lab project outside the repository). Each was counted at both ends:

| Protocol | What was sent | Result |
|---|---|---|
| TSEND_C / TRCV_C, TCON_IP_v4 in the program | a counter and a fixed 12345, ID 1, ports 2001/2000 | more than 5700 messages received, 0 errors once running |
| MB_CLIENT / MB_SERVER | four holding registers, 16#ABCD among them, port 502 | about 4900 writes, 0 errors |
| PUT / GET over a configured S7 connection | 4242 written, 777 read back | about 3800 of each, 0 errors |

Facts kept for the generators that come next: with DATA in an optimized block `LEN := 0`; TSEND_C gave 100 errors 16#80C5
at start-up (the passive end not yet listening) and none after; MB_CLIENT's REQ is level-triggered and MB_SERVER's
registers live in a global DB; **PUT and GET have no BUSY output**, so the rising edge comes from a "pending" flag cleared
on DONE/NDR or ERROR; the remote DB of PUT/GET must have standard access. Downloading again needs the full cycle - delete
the instances, close and reopen the project, create them again - as "One download per session" below records.

**Fault 1, the important one: connection IDs were printed without their base.** Openness gives `LocalConnectionId` as
text, **hexadecimal with no prefix**: `100` is 16#0100. PUT and GET with `ID := 100` (16#64) fail with STATUS 1 on every
call and say nothing more; with `ID := W#16#0100` they work. Ten connections made in a row read 100 to 109 and then
**`10A`**, TCP as S7: one numbering, hexadecimal. `CreatePlcConnection` and `GetPlcConnections` passed `100` on unchanged.
Now `PlcConnectionId` (Portable) reads it once and strictly - one to four hexadecimal digits, nothing else, in the range
the V21 help gives for every instruction's ID, W#16#0001 to W#16#0FFF - and it is only ever shown with its base:
`ID 16#0100 (W#16#0100 in SCL)`; meta carries `localId` `16#0100` and `localIdScl` `W#16#0100`. Text that is not an ID is
reported as unreadable and **not echoed**. `PlcConnectionEnd`, `PlcConnectionEnds` and `PlcConnectionSummary` moved to
Portable (they hold no Openness type) so the line is tested without TIA Portal, in `PlcConnectionDescriptions`, which also
writes any control character in a name as a space: a project cannot forge a line of the list.

**Fault 2: compiles gave a warning count and no warning text.** `CompilationReport.Warnings` filters like `Errors`; the
answer of CompileSoftware, CompileHardware and DownloadToSimulation carries them in `warnings`, apart from the errors a
fix loop reads, at most 50 (`CompilationLines.MaximumWarningsQuoted`) and a line counting the rest.

**Fault 3: `OpenProject` said only "Failed to open project"** when the cause was that no TIA Portal was connected (here, a
freshly built server waiting in TIA Portal's Openness prompt). `ProjectOpenFailures` now asks whether a TIA Portal is
connected: if not, the answer names `Connect` and the prompt; if one is, it says TIA Portal did not hand the project back
(a holder under a path that does not compare equal, or one that closed it after the scan) and stays an operation failure.

**Review** (`/code-review high`, seven findings, all fixed): the first version of fault 3 assumed "not connected" was the
only road to `false`, and would have sent a connected caller to `Connect`; a compile run as a job (`runAsJob`) kept only the
message and lost errors and warnings, now kept by `ResponseMessage.DescribeAsJobResult`, which `ResponseCompileSoftware`
overrides with `CompilationLines.FormatJobResult`; a `|` in a name could shift the columns of a connection line (now written
`/`); compiler lines quote block names and comments, so they go through the same one-line rule, `ProjectText.MakeOneLine`; the
meta of `CreatePlcConnection` says `localIdUnreadable`/`partnerIdUnreadable` instead of a bare null; `Test70` checks both
IDs were read before comparing them.

**Tests:** Governance **1613/1613** (`PlcConnectionIdTests`, `PlcConnectionDescriptionsTests`, `CompilationLinesTests`,
`ProjectTextTests`, `ProjectOpenFailuresTests`, `ResponseMessageTests`). Each fix was taken out again to see a test fail:
the ID read as decimal (11 fail), `|` kept, the connection not asked, compiler lines unsanitised, the job without warnings. `Test70PlcConnections` asserts the value
16#0100 now; not run, it needs TIA Portal closed. Server and test projects build with 0 warnings. The new server was not run
against TIA Portal: its first connection waits for the Openness prompt, which nobody answered.

**Openness suites run 2026-12-06 against TIA Portal V21:** `Test70PlcConnections` 12/12 (the ID now asserted as 16#0100);
`Test5McpServer`, `Test16GuardedWrites`, `Test17WritesApplied`, `Test38History` 155/155.

**`GenerateTcpLink`, the first generator - 2026-12-06.** One description of both ends (name, active end, passive end,
values) gives the SCL of each: TSEND_C with TCON_IP_v4 on the PLC that connects and sends, TRCV_C on the one that listens.
Each end names the other's real address and port because both come from the same description; set by hand, that mirror is
where a link breaks. Read-only: it returns source for WriteScl and touches neither TIA Portal nor a project.

- **Checked before a line is written** (`TiaMcpServer.Portable/Communications/`): the name is ASCII letters, digits and
  underscores, a letter first, at most 40 (narrower than TIA Portal on purpose: no quote, comment or line break can reach
  the source, and no look-alike letter can make two names that read the same); addresses are four decimal octets
  (`Ipv4Address`, now shared with `IpSettingsRule`) and must be one PLC's - not 0.x.x.x, loopback, multicast or
  broadcast - and different at the two ends; ports follow the V21 help, "Assignment of port numbers": 1 to 49151, the
  range every S7-1200 and S7-1500 takes, and 0 only as the local port of the active end - minus the ports the CPU keeps
  for itself, measured below; connection IDs 1 to 4095 (`PlcConnectionId.Create`); 1 to 2048 DInt per message, TSEND_C's 8192 bytes on an S7-1200. A refused name is not
  echoed back.
- **The SCL carries what the measurement taught:** LEN 0 for optimized data, REQ raised again only when TSEND_C has
  finished, the send buffer refreshed only while no job runs (TSEND_C reads DATA until the job ends, so a message never
  mixes two cycles), CONT following `enable` so switching a block off closes its connection, the ID written `W#16#0005`.
- **Measured in PLCSIM Advanced**, the generated source written unchanged into the lab project (link `Lab`, 192.168.0.11
  port chosen by the CPU, ID 5, to 192.168.0.12 port 2100, ID 6, 4 DInt): both compiled with 0 errors and ran with 0 errors.
  A check written into the receiving PLC's Main, run in the cycle each message arrived, counted **1781 messages, 0 wrong,
  0 out of order**; after the review's buffer fix, measured again with the new source: **1729, 0 wrong, 0 out of order**.
- **A trap found on the way: `ReadSimulationTags` is not a snapshot.** Reading `values[0]` and `values[3]` in one call gave
  a pair the sender never sent (40170 is not 8701 + 31415): the tags are read one after another and messages arrive
  between them. Consistency is checked inside the PLC, in one cycle, never across a multi-tag read.
- **Tool parameters as objects:** `active` and `passive` are JSON objects (`address`, `port`, `connectionId`), bound by
  `TcpLinkEndArgument`'s constructor; measured over stdio with the built server. A quoted name with `END_FUNCTION_BLOCK`
  and a loopback partner were refused there too.
- **Also seen:** the PLCSIM Advanced runtime came back in Softbus mode after a restart; switching it to TCP/IP with a project
  open left the next download unable to connect until the project was closed and reopened.

**Review (`/code-review high`), 2026-12-06 - eight findings, all fixed:**

- *Important:* the sender copied `values` into the buffer every cycle, also while TSEND_C was still sending it; PLCSIM
  did not show it, a real CPU can send a message half from one cycle and half from the next. Now guarded by `NOT BUSY`.
- *Important:* `ProjectText.MakeOneLine` let U+2028/U+2029 through (line breaks to JSON and JavaScript readers) and
  invisible format characters (right-to-left override, zero-width). All now become spaces.
- A device name holding `ID 16#0001` could put a false ID ahead of the real one in `GetPlcConnections`: each end now
  starts with its ID, before any text from the project.
- `Ipv4Address` refuses leading zeros (`010` is 8 to many tools; it was read as 10) and no longer echoes a refused
  address with its line breaks. **This also tightens `SetIpSettings`**, which shares the parser. `GenerateTcpLink` also
  refuses all of 0.x.x.x (through `IsUnicastHost`, which `SetIpSettings` does not use).
- The OpenProject failure named `GetProjects`, a tool that does not exist; it now names `Connect` with `projectPath`.
- A compile whose warnings partly came without text now says how many TIA Portal counted and how many had text.
- Methods renamed to start with a verb, as the naming rule asks (`MakeOneLine`, `DescribeLine`, `QuoteWarnings`,
  `FormatJobResult`, `ProjectOpenFailures.Explain`, `PlcConnectionId.Create`, `GetOctet`, ...).

**Second review round, 2026-12-06 - seven findings, all fixed:**

- *Important:* ports the CPU keeps for itself were accepted. The reviewer said the V21 help lists them; it does not -
  "Assignment of port numbers" gives only ranges, and messages 314:13/314:25 only say a port "is reserved and therefore
  cannot be used". So they were measured: in PLCSIM Advanced V8 (CPU 1512C) a passive TRCV_C on **80, 102, 161, 443,
  34962 and 34964** fails every call with **16#80A2, "Local port is being used by the system"**, after compiling and
  downloading cleanly; 20, 21, 25, 53, 123, 502 and 4840 listened (16#7002). Those six and 34963, between the two
  PROFINET ports, are refused (`CommunicationPorts`). A real CPU, or one with more services on, may keep more.
- `SetIpSettings` quoted the caller's untrimmed mask or router in later refusals (pre-existing): now the value read.
- `GetPlcConnections`: an end with an empty field left a double space; empty fields are left out.
- A compile's message sent the reader to Messages, which no longer holds the warnings: it now says where they are.
- OpenProject's operation failure repeated the path the caller's own text already names.
- `McpServerProject.cs` was 306 lines (pre-existing): OpenProject and RetrieveProject moved to
  `McpServerProjectOpening.cs`.
- STATUS named methods from before the rename.

Seen on the way: a global DB cannot hold an array of FB instances ("An ARRAY of multi-instances is not permitted here");
one instance DB per call compiles.

**Openness suites after both rounds, 2026-12-06, TIA Portal V21:** `Test70PlcConnections`, `Test5McpServer`,
`Test16GuardedWrites`, `Test17WritesApplied`, `Test38History`, `Test21Project` - **172/172**.

**Tests:** Governance **1717/1717** (`Ipv4AddressTests`, `CommunicationNameTests`, `TcpLinkSpecificationTests`,
`TcpLinkGeneratorTests`, and new cases in the reviews' classes). Taken out again to see a test fail, each one caught: the
mirror crossed, loopback let through, a quote allowed in a name, one address at both ends, the buffer unguarded, U+2028 or
format characters let through, leading zeros, 0.x.x.x, the unsanitized echo, the ID behind the device name, the missing
count line, the nonexistent tool; and in the second round the system ports let through, a measured-free port refused,
the double spaces, the missing pointer to Warnings, the mask and router echoes, the repeated path.

**Next:** Modbus TCP (MB_CLIENT/MB_SERVER) and PUT/GET generators on the same base, each measured in PLCSIM before it is
called done; reloading in PLCSIM still costs about ten calls.

### GSD/GSDML offline: read, search, check before installing - 2026-12-04 (roadmap 2.12), branch `work/gsd-devices`, not committed

Everything here works **without TIA Portal**: it reads files only, and was run against this PC's real files through the
built server over stdio (TIA Portal was open with a class project and was not touched).

- **`TiaMcpServer.Portable/Gsd/`** reads GSDML (safe XML: no DTD, no resolver, 32 MB cap, declared encoding honoured) and
  PROFIBUS GSD (comments, `\` continuation, `PrmText`, `ExtUserPrmData`, modules, config identifier bytes in general and
  special format). It gives vendor, device, head modules and modules with the catalogue type identifier, input and output
  bytes, and each parameter's byte and bit position, type, default, allowed values and named values. `GsdParameterCodec`
  decodes and encodes parameter bytes (big-endian, refuses unknown names, values not allowed, values too wide and fixed
  parameters, keeps untouched bytes) for the later `GetPrmData`/`SetPrmData` tools.
- **Four MCP tools, read-only, no Openness gate:** `FindGsdFiles` (search shipped, installed and a folder of one's own by
  vendor, product, family or order number; 155 files on this PC, 0 unreadable; a PROFIBUS file in several languages is
  listed once), `GetGsdFile` (one file; with `itemId`, every parameter), `GetProjectGsdFiles` (the files a project
  carries in `AdditionalFiles\GSD` and whether this machine has them), `CheckGsdInstall` (pictures next to the file,
  other versions of the same device, and the steps for TIA Portal's dialog).
- **Measured on this PC:** installing a GSDML through the dialog copies it in lower case to
  `ProgramData\Siemens\Automation\Portal V21\data\xdd\gsd\<name>\` with its `GraphicFile` picture as `.bmp`, and
  **compiles** it to `data\xddint\GSD_<name>.manifest` and `.mdd.bin.pkg` plus `data\hwcn` catalogue entries. A copy
  alone is reported as `CopiedNotCompiled`, never as installed. TIA Portal V21 has **no `TIA_Opns` registry key**; the
  installation folder is read from `_InstalledSW\TIAP21\Global\Path`. A project keeps its GSD files flat in
  `AdditionalFiles\GSD`.
- **No install tool, on purpose.** Openness has no install member; `SupportPackageInstaller.exe` takes `.isp` support
  packages only (V21 help, "Installing support packages automatically"); a copy is not compiled. `CheckGsdInstall`
  leaves the file checked and says which folder to pick in Options > Manage general station description files.
- **Reviewed the same day** (`/code-review high`, run by a background agent) and fixed: modules built from shared
  submodules (`SubmoduleItemRef`, 124 modules in 8 shipped SINAMICS files) read as 0 bytes, now their fixed submodules'
  size and parameters, or no size (`null`) when a subslot takes one of several telegrams; a folder that may not be opened
  (junctions in Documents) failed the whole search, now folders are walked one at a time, links skipped, unopenable ones
  reported, at most 5000 folders; file system errors reached the client as a bare "An error occurred", now
  `InvalidParams`/`ExportFailed` with the reason; `Changeable="0"` was read as changeable; a copied PROFIBUS GSD is
  `Unverified` rather than a guessed state; a bit area crossing its byte is refused; "UR" no longer matches "SECURITY"; the
  catalogue is read once per call, not once per result. Each fix has a test in `GsdReviewFixesTests`, and each test was
  checked to fail with its fix undone.
- **Tests:** 96 GSD tests in `TiaMcpServer.Governance.Test` (`Gsd*Tests`, `Profibus*Tests`); the whole suite 1560/1560,
  Spec 133/133, OpcUa 33/33; the server builds with 0 warnings.

**Still open, needs TIA Portal closed for the tests:** whether TIA Portal compiles a copied file at its next start; the
PROFIBUS catalogue type identifier and user-install folder; `GetPrmData`/`SetPrmData` on a real device (tools
`GetGsdParameters`/`SetGsdParameters`, guarded, with a backup of the bytes); `GsdExportProvider` for an I-Device and its
transfer areas. PLCSIM Advanced does not simulate PROFINET IO, PROFIBUS DP or I-Device traffic (its manual, section
3.7.1): only the PLC side of a GSD device can be tested there.

### GSD/GSDML on V21, first look, offline - 2026-12-04 (roadmap 2.12)

Read from `PublicAPI\V21\net48` and the disk; TIA Portal was not started or attached. The API has `GsdDevice` and
`GsdDeviceItem` (identity, `IsProfinet`/`IsProfibus`, `GetPrmData`/`SetPrmData`), `Device.IsGsd` and `GsdExportProvider`.
A search of the API documentation for type and method names found **no way to install a GSD file**. GSDML files are
installed on this PC under `C:\ProgramData\Siemens\Automation\Portal V21\data\xdd\gsd` (among them Universal Robots,
ABB Robotics and PNET) and under `Program Files\...\Portal V21\Data\XDD\GSD`. **To measure, on a TIA Portal the tests
start:** whether `FindCatalogEntries` returns the installed UR device, whether `AddDevice` accepts its type identifier,
and then plugging modules, the IO system, the device name, the parameters and the compile.

**Measured the same day on V21** (`Test85GsdDevices`, 3/3, on a retrieved copy of the fixture): an installed GSDML is in
the catalogue as `GSD:GSDML-V2.31-UR-UR-20160505.XML/DAP/DAP 1` (head module) and `.../M/ID_Mod_11` to `ID_Mod_20`
(modules), under `Other field devices\PROFINET IO`. **The existing tools build it with no change:** `AddDevice` adds it,
`GetPlugLocations` shows the DAP in slot 0 and slots 1-10 free, `PlugModule` plugs a module, `CreateIoSystem`,
`ConnectDeviceToSubnet` and `AssignDeviceToIoSystem` put it in the PLC's IO system (address 192.168.0.3, PROFINET name
`robot_ur` given by TIA Portal), and the PLC's hardware compiles with the same 0 errors as before (one warning more).
Still open: installing a GSD file, reading and setting its parameters (`GetPrmData`/`SetPrmData`), a PROFIBUS GSD.

### Roadmap updated with GSDML, communications and field findings - 2026-12-04, docs only, not committed

`docs/ROADMAP.md` gained a weighted progress table (**about 51 % of the whole goal** after GSD, below, a judgement, not a measurement) and
sections **2.12** (GSD/GSDML), **2.13** (industrial communications) and **2.14** (frictions found using the server from
2026-11-10 to 2026-12-03, to reproduce on 0.0.21), plus electrical schematics in 2.7. Nothing was built or run. Found while
checking: release 0.0.21 is three commits ahead of `main` on `work/release-0.0.21`, with no pull request and no tag, and
Claude Code still registers 0.0.20-v21.

### Release 0.0.21, and versions tagged from now on - 2026-11-25, branch `work/release-0.0.21`

The version had stayed `0.0.20` since 2026-10-16 while 43 pull requests (#46 to #88) merged under it, and the server
registered in Claude Code (`tools/tia-station-mcp-0.0.20-v21`, built 2026-11-10) lacked everything since #68. So the version
is now **0.0.21** (`AssemblyVersion`; `GetState` reports it and `Test5McpServer` checks it against the project file), and
**`CHANGELOG.md`** records what each release brings, with an upgrade note: TIA Portal trusts the new executable only after
asking again, and the write tools added since 0.0.20 need their targets in the write policy. `policy.example.json` now
allows, in Study Mode, the devices TIA Portal names by default (`HMI_*`, `PLC_*`, `PC-System_*`): creating an HMI kept
being refused because `HMI_1` was named nowhere, though the server builds such devices reliably now.

At her request, releases are **tagged from now on**: an annotated tag `vX.Y.Z` on the merge commit in `main` that carries the
version, the artefact packed by `scripts/New-Release.ps1` from that clean tag, and a GitHub release holding the zip and its
SHA-256. A tag is made only on her word, as any commit or push.

**Next:** merge, tag `v0.0.21`, pack, install into `C:\Users\mamem\tools\tia-station-mcp-0.0.21-v21` with the current
`policy.json`, register it in Claude Code in place of 0.0.20-v21 (kept for going back), and add the new policy targets she
approves.

### The roadmap brought up to date with what closed on 2026-11-24 - 2026-11-25, branch `work/roadmap-and-unified-runtime`

The reorganised `docs/ROADMAP.md` (2026-11-22, below) was written before the work of 2026-11-24 merged, so it is committed
here with that work marked: section **2.1 "Both"** (the PLC-HMI connection without a template and the template on V21, done
2026-11-11, with devices in a group and the secret in the policy added 2026-11-24, PR #87), section **2.2** (libraries, met
2026-11-24, PR #84), the **PEEK/POKE** items of 2.3 (closed 2026-11-24, PR #85, two left), the **tag address** nit, and the
**drives** item of 2.4 with its study (`DRIVES-AND-SERVOS.md`, PR #86) and the measurements still to run. Added at her request: in 2.3 and 2.7, **TIA Portal's
instructions as they are really programmed**, a study and checks per family, starting with `NORM_X` and `SCALE_X`
(normalising and scaling analog values). Nothing was measured or built; this branch also carries the two entries of 2026-11-22 below, which had stayed uncommitted.

### Simulating the Unified panel: what Openness offers, measured - 2026-11-22, branch `work/v21-unified-runtime`

First step of HMI-COVERAGE S2 and S3 for WinCC Unified. A read-only probe on a new PC station with WinCC Unified PC RT (V21), in
a TIA Portal the test started, found:

- The Unified HMI's device item offers a **`DownloadProvider`** and no `OnlineProvider` and no `ICompilable` (the compile goes
  through the station, as `Test41UnifiedCompile` already does). The station's network card item offers an `OnlineProvider`.
- That `DownloadProvider.Configuration` is **null** for the HMI, and its `Download` takes either **a directory**
  (`Download(DirectoryInfo, DownloadConfigurationDelegate)`, a download to a folder) or an `IConfiguration` the HMI does not
  have. So Openness gives no connection to download through and **no way to start the runtime simulation**; nothing about it is
  in `HmiUnified` either (the API documentation has no simulation member there, only in `Step7`).
- The runtime is installed on this PC (`C:\Program Files\Siemens\Automation\WinCCUnified`, with `WebRH`, `StationConfigurator`
  and `SIMATICRuntimeManager.exe`), and two of its trace services run. Whether a package downloaded to a directory can be loaded
  into that runtime from outside TIA Portal's window is **not measured**, and doing it changes the machine's runtime, not a project.

Test classes that touch Openness types in a signature or a generic constraint make MSTest fail the discovery of **every** class in
the assembly ("no detectó pruebas ... Referencia a objeto no establecida"), because Openness is resolved only at initialisation:
keep those types inside the method bodies, and write `global::Siemens.Engineering` there, as `TiaMcpServer.Siemens.Engineering`
is a class of ours.

### The roadmap reorganised - 2026-11-22, branch `work/roadmap-reorganised`

`docs/ROADMAP.md` was rewritten at the user's request, because it had grown into phases, waves and tables that no longer
matched the work. It now has four parts: **what is built** (twenty areas, each with what it is and what it settled), **what
is missing** (eleven areas, each with its "done when", in the order she fixed: HMI and libraries first, multiuser, safety and
Workshop Mode last), **class material** (the exercises and the corpus, which by her decision of today are not items of the
construction) and **reference** (the starting point, the two modes, the architecture, the prior art and the decisions taken,
unchanged). The phase numbers and the waves A to L cited elsewhere in this file are those of the previous version, in git
history. Nothing was measured; the table of what is built was checked against the sections of this file, and the figures are
today's (179 tools, 1,387 governance tests).

### A PLC, its HMI and their connection, as a device group template built by the server alone - 2026-11-24, branch `work/v21-hmi-connection-template`

Roadmap 2.1, "Both": the connection without a template and the template measured on V21. Checked against `main` first:
both were already done on 2026-11-11 (`CreateHmiConnection`, `Test66`; the template on `HmiTemplateProject.zap21`, `Test62`,
PR #69), and of the review findings listed on `5edb73e` all but three were fixed then. What was left is below. Measured on
TIA Portal V21 by a throw-away probe (not kept), in a TIA Portal the tests started, on new projects and a retrieved fixture:

- **A device group and devices in it are created through Openness.** `DeviceUserGroupComposition.Create` makes the group and
  `DeviceUserGroup.Devices.CreateWithItem` a CPU 1512C or a PC station in it, plugged as one at the top.
- **The network tools could not reach a device in a group.** `GetNetworkTopology` gave `PLC_1/PLC_1/PROFINET interface_1` for
  a PLC in `Cell`, and `CreateSubnet`, `ConnectDeviceToSubnet` and `SetNodeAddress` answered "Device item not found" for the
  paths it had just given; `SetFullAccessOfAddedDevice` looked only at the top of the project. So a group could not be wired.
- **A placed template keeps its connection, to its own PLC.** The fixture's group placed twice: `HMI_Connection_1` to `PLC_1`
  and `HMI_Connection_2` to `PLC_2`, both valid; the copy is not wired to the first copy's PLC. The subnet does not come with
  the group: the nodes arrive on no subnet even where the template's were on one (closes the open point of 2026-11-11).
  Placing a group built through Openness a second time renamed `Cell` to `Cell_1` (the fixture's `Group_1` became `Group_2`).
- Without a password for the PLC's confidential data, the HMI's connection does not compile either ("Invalid certificate
  configuration, please recompile your PLC").

**Built:**

- **`AddDevice` and `AddPcStation` take `groupName`**: the station is created in that device group at the top of the
  project, made when it is not there and removed again when the creation fails; a name with `/` or a device's name is refused.
  The policy target is `Group/Station`. `PortalDeviceGroups`.
- **Device paths start at the group** (`DevicePathRoot`), in the network topology and the hardware layout, so every path
  `GetNetworkTopology` gives resolves. Devices outside a group keep their paths.
- **`CreateDevicesFromTemplate` proposes on the secret too**: `secret/NAME` (`ChangeTarget.Secret`), nested with the project
  and the library through `TargetToPropose`. A policy that let a session place templates no longer lets it use every password
  stored on the machine; **an existing policy needs `secret/NAME` added** to keep placing with a secret.
- Descriptions that V21 made false corrected: `CreateDeviceGroupTemplate` no longer says the group must be made by hand.
  `PlcProtection` moved to its own file (`PortalDeviceTemplates.cs` was past 300 lines); a misplaced remarks block in
  `PortalHmiConnections` moved to its method; the tests share one made-up secret store (`MadeUpSecrets`).

The 2026-11-09 review findings, closed: the policy target (project, library, and now the secret); the subnet found first;
the topology recorded; `SubnetConfigurator.Connect`; nested groups; devices without Ethernet and PLCs already protected
named; `UnifiedRollback.Undo`; empty addresses; the description. **Not done:** a per-device `renamedByTiaPortal`, as the
names inside a device group master copy are not readable through Openness (2026-11-24, 2.2), so a device's name in the
template cannot be compared; the answer gives the names as they now are, and the group's flag. The placement still walks the
devices about three times.

**Tests:** Governance **1458** passed, 2 skipped (`ChangeTargetSecretTests`, 4 new). Against TIA Portal V21:
`Test84DeviceGroupTemplates` 9/9 (new: the cell built in a group through the server, made a template, placed with a secret,
its PLC compiling with 0 errors and its HMI connected; placed twice, each HMI connected to its own PLC; no HMI error about the
connection; topology paths and `CreateSubnet` in a group; a group path refused; a group taken back when the device fails).
Then, after the last change, `Test16GuardedWrites` (one new refusal: a policy allowing the project and the library but not the
secret), `Test62`, `Test66`, `Test12`, `Test24`, `Test26`, `Test43` and `Test84` together: **183/183** (21 min). Build: 0 warnings.

**Independent review, 2026-11-25** (two rounds, security first). Fixed, each with a test:

- **A station named with `/` could be created outside the group a policy meant.** `AddDevice(deviceName: "Cell/PLC_9")`
  proposed `Cell/PLC_9`, the same target as `PLC_9` in group `Cell`, so a rule `Cell/*` let a top-level station through.
  `StationNameRule` (Portable) now refuses `/` in `deviceName` and `stationName`, and holds the group's one-level rule too
  (`StationNameRuleTests`, 4; `Test84` `AddDevice_ANameWithTheSeparator_ThrowsInvalidParamsAndAddsNothing`).
- **The rollback changed the error's category.** A device refused in a new group was rewrapped as `WriteFailed` (an operation
  failure), the same order number at the top being `InvalidParams`. The group is now removed and the creation's own exception
  rethrown; only a failed removal replaces it (`AddDevice_AnUnknownTypeInANewGroup_ThrowsInvalidParamsAsAtTheTop`), and a group
  that was already there is left with its stations (`AddDevice_AnUnknownTypeInAnExistingGroup_KeepsTheGroupAndItsStation`).
- `Test16` `AddDevice_InAGroupThePolicyDoesNotName_IsRefusedOnGroupAndStation`: a rule naming the station alone, as policies
  written before groups do, refuses it in a group, for `AddDevice` and `AddPcStation`.
- The remarks of `DescribeAddedDevice` had been left on the new `AddDeviceInGroup`; moved back.

Checked and not changed: every caller of the topology and layout readers (the snapshot and backup files, whose rows for a
device in a group now start with the group: a one-time diff), every lookup that splits device paths (the item, device and
software lookups already read `Group/Device/Item`), the secret (its name matches the store's, case aside; its value reaches no
log, message, audit entry, plan or backup), and `Backups.Allocate`, which sanitises `/` in a target.

**Tests after the review:** Governance **1462** passed, 2 skipped. Against TIA Portal V21, in a TIA Portal the tests started:
`Test84` **12/12**; `Test16`, `Test62`, `Test66`, `Test43` **150/150**; `Test12`, `Test13`, `Test24`, `Test26`, `Test27`,
`Test29`, `Test39`, `Test65`, `Test7` **84/84**. Build: 0 warnings, 0 errors.

**Open:** the reorganised roadmap with section 2.1 is not on this branch (it is uncommitted in the main checkout), so its
"Both" item is not marked here: both halves are done. A deny rule written without the group (`PLC_0/Safety/*`) does not
reach a `PLC_0` created in a group (`Cell/PLC_0/...`): that was so for any grouped device before this branch, but the branch makes
grouped devices easy to create, so a policy with a broad allow should write its denies with `*` in front. `.tia-mcp/policy.example.json`
still lists five target families and names neither groups nor `secret/`. A device group of more than one level (`groupName` is one level); the
HMI runtime's password and start screen, which a new Unified runtime still needs (`mejoras`).

### Drives and servomotors: what Openness V21 offers, studied offline - 2026-11-24, branch `work/drives-and-servos-study`

A study, no product code: **`docs/DRIVES-AND-SERVOS.md`**, built like `PEEK-POKE.md` (every statement sourced or tagged
INFERRED / MEASURE). Sources are the installed API XML, the V21 help packages, the PLCSIM Advanced V8.0 manuals and the
registry, read as files; TIA Portal was not started. **Nothing in it is measured yet.**

- **Startdrive is installed**: SINAMICS Startdrive Advanced V21.0 Upd1 (G120 family and S120/S200/S210/G220…). The V90 PN is
  not a Startdrive device: it comes as hardware support package HSP0185. Its license was not checked.
- **Technology objects are in `Siemens.Engineering.Step7.dll`**: `PlcSoftware.TechnologicalObjectGroup.TechnologicalObjects
  .Create(name, "TO_PositioningAxis", version)`, `Find`, `Import`, `Export`, `Parameters.Find(name).Value` (most TO DB tags,
  plus `_`-prefixed connection parameters), compile through `ICompilable`, hardware connection through
  `AxisHardwareConnectionProvider` (`Connect(DeviceItem)`, bit addresses, DB member, analog tag).
- **Drives are in `Siemens.Engineering.Startdrive.dll`** (`Siemens.Engineering.MC.Drives`): `DriveObjectContainer` →
  `DriveObject` → `Parameters`, `Telegrams` (`InsertMainTelegram`, `CanChangeTelegram`), online parameters, factory reset,
  safety acceptance. **V21 moved `Connect(Telegram)`** to `AxisEncoderHardwareConnectionSDRInterface` in that DLL. The
  Openness NuGet package references every DLL in `PublicAPI\V21\net48`, so the server already builds against it here.
- **The technology version is bounded by the CPU firmware**: the V21 help's newest is V10.0, which needs FW V4.1; the
  fixture's 1511 V4.0 can run V7.0–V9.0 at most, V9.0 only on article *10-0AB0.
- **No drive needed for the "done" criterion**: `<TO>.Simulation.Mode = 1` simulates the axis inside the CPU (MC_Power enables
  at once, MC_Home completes at once). PLCSIM Advanced simulates no SINAMICS drive and no PROFINET device; unlike classic
  PLCSIM it leaves the TO's real/simulation choice to the project.
- Proposed (not built): read tools for TOs and drive telegrams, guarded `CreateTechnologyObject` /
  `SetTechnologyObjectParameters` / `ConnectAxisToDrive`, an `SclMotionRules` checker (`Execute` as constant, `Velocity` 0,
  move without home or power, unread `ErrorID`…), and the download plan showing which axes are real. No online drive writes.

**Next:** measurements M1–M17 of the document, on a copy of the fixture in PLCSIM Advanced, when TIA Portal is free. Open
questions there: the Startdrive license, whether the PLCSIM API can read a TO's `ActualPosition`, the fixture CPU's article
number, and whether `Siemens.Engineering.Startdrive.dll` exists on a V21 machine without Startdrive.

### `CreateTag` checks the address; PEEK/POKE open items closed - 2026-11-24, branch `work/v21-tag-address-and-peek-poke`

Built with 0 warnings; 1431 governance tests pass (2 skipped, as before). Against TIA Portal V21, `Test83SclMemoryAccess`,
`Test25Tags`, `Test76TagTableEdits` and `Test16GuardedWrites`: 133/133.

- **`CreateTag` refuses an address that is not one** (measured 2026-11-19: `Tags.Create` takes any text). The regex of
  `TagTableEditReader` is now `PlcTagAddress` (Portable), used by `EditTagTable` and by `TagDefinition.ForTag`, which the
  `CreateTag` tool builds its definition with: an input, output or memory bit (0 to 7), byte, word, double word or long
  word, kept in upper case; anything else is `InvalidParams` naming the tag. `[0-9]` instead of `\d`, which in .NET also
  matches digits of other scripts. `CreateConstant` keeps the plain constructor: its value is not an address.
- **`peek-poke-missing-db`** (error): a constant `DBNUMBER` with `AREA` 16#84 that no DB of the program has (M6: returns 0,
  ENO FALSE, CPU in RUN). Judged only when the program's DBs were read: `ProgramDataBlocks` (Portable) carries the numbers
  of every DB and of the optimized ones, and `ProgramDataBlocks.Unknown` says nothing is missing.
- **`peek-poke-peripheral`** (warning): 16#2 in PEEK or PEEK_BOOL, 16#1 in POKE or POKE_BOOL, either in POKE_BLK - not in
  the help's list for that instruction; it compiles (M8), and the message says run time is not measured.
- **Only the DBs named as constants have their `MemoryLayout` read**; every DB's number is still read, for the missing
  rule. A source that names no DB by a constant does not read the project at all.
- **Workshop Mode sees the findings before the write.** `WriteScl` runs the rules that need only the text
  (`SclMemoryAccessRules.CheckText`) before the guard and appends them, rule and line, to the change request's value
  (`SclMemoryAccessSummary.ForPlan`), which the plan shows and the audit trail keeps. Nothing in `Governance/` changed.
  After the write every rule runs against the program, as before. The value also feeds the documentation lookup, so a
  plan with findings now asks the index about those rule names too.

Each new rule has a governance test that fails when the rule is taken out (checked by removing each one: missing DB,
peripheral, address pattern, `ForTag`'s check, the plan suffix, the named-DB list). `Test83SclMemoryAccess` (3, on a
retrieved copy of the fixture: DB 60000 reported missing, an optimized DB written by `WriteScl` reported optimized, a
standard one not) passes.

Still open from the 2026-11-18 list: `peek-poke-peripheral-on-1200` (needs the CPU family) and
`poke-blk-dbnumber-types`; and no Openness test drives the `WriteScl` tool itself, so the plan suffix is checked only
through `ChangePlan` in the governance tests.

### Libraries, master copies and types closed (roadmap 2.2) - 2026-11-24, branch `work/v21-library-closing`

Item 2.2 of the roadmap, checked against what existed first: choosing a type's default version and deleting a type were
already built and tested (2026-11-15, `Test72`), so they were not touched. Measured on TIA Portal V21 (Update 2) before
building, by probes on copies of the class project 0967_1 run as throw-away tests (not kept):

- **A block or PLC data type type cannot get a new version without an instance.** `LibraryTypeVersion.Edit()` is refused for
  both, with an instance in the program or without one ("A test environment is required ... at least one instance of the type
  or version must be available in the project"). `Edit(LibraryTypeInstanceInfo)`, with an instance from `FindInstances`,
  starts the next version in work and moves that instance onto it (the block is inconsistent until compiled). So "a version
  without a test instance" is not possible on V21; the server makes it one tool call away instead (below).
- **`UpdateProject` removes PLC instances instead of updating them.** `LibraryType.UpdateProject`, `ProjectLibrary.UpdateProject`
  and `GlobalLibrary.UpdateProject`, every overload, compiled or not, in the root or a group, out of date or up to date, in the
  first PLC or a second one: the instance was gone from the program afterwards, without an error (seven runs). Not used.
- `PlcBlockComposition.CreateFrom(CodeBlockLibraryTypeVersion)` creates a block from a type; on a program already holding the
  instance it answers with that one for the same version, and creates `FC_Kit_1` without a word for another. A global
  library's version instantiates directly too.
- `LibraryTypeVersion.CompareTo` (and `LibraryType.CompareTo`, `MasterCopy.CompareTo`) compare only what describes the object:
  GUID, number, default, author, comment, time, library - never the content. `ExportAsDocuments(dir, name, "SimaticSD", None)`
  writes a version's content as `.s7dcl` for a block type and a data type alike (`"s7dcl"` as the format is refused).
- `ProjectLibrary.UpdateLibrary` on a type a global library already holds adds the project's released versions it lacks, with
  their GUIDs (types and versions keep their GUID in a global library), and makes the newest the default; a version in work is
  not taken.
- `UserGlobalLibrary.Archive` refuses a library with unsaved changes and a target already holding the name; `Retrieve` into an
  empty folder unpacks the library into a folder of its own and opens it, into a folder holding anything it is cancelled.
- `MasterCopy.Delete` works; `MasterCopyUserFolder.Delete` deletes the folder with everything in it, without a word.
  `MasterCopyComposition.CreateFrom` into a folder holding the name renames to `FC_Kit_1`. A watch table, although an
  `IMasterCopySource`, is refused as a master copy on V21; a block group, a tag table group and a device are taken; creating
  from a block group master copy with `ThrowIfExists` over a name the program holds fails with "A required argument was null".
- `LibraryTypeUserFolderComposition.Create` makes type folders, nested too. Nothing moves a type between folders.
- Found by the end-to-end test's runs: over a library type's instance in work, `WriteScl` (`GenerateBlocksFromSource`) is
  refused, and so is `ImportBlocksFromDocuments` with Override ("an object with the name 'FC_Kit' already exists in the plc");
  the content of a version in work is written through the type, with `CreateLibraryTypeVersionFromDocument` and
  `replaceInWork`. For a type in a global library, `GetSupportedExportFormats` ("Cannot get supported export formats for a type
  in the global library") and `ExportAsDocuments` ("Cannot export a version of a type in the global library") are both refused,
  so a global library's versions are compared on what describes them, and by content once copied into a project.

**Built** (nine tools, one extended):

- `CreatePlcBlockFromLibrary` - a block type into a program, in a group; a name held (or a dependency's) is refused first,
  and a rename is caught and undone.
- `EditLibraryType` takes `softwarePath`: a block or data type type is edited through its instance there; with no instance
  the refusal names `CreatePlcBlockFromLibrary`/`CreatePlcTypeFromLibrary`, with an older one `UpdatePlcLibraryInstances`
  (`LibraryInstanceRules`). Governed as program plus type.
- `UpdatePlcLibraryInstances` - moves a program's instances to a released version by deleting each and creating it again from
  that version in its group; compiles before and after and puts every instance back when the errors go up; a function block
  is refused (its instance DBs were not measured), and so is an instance on a version in work (the test instance that version
  is edited through). Program backup first.
- `CompareLibraryTypeVersions` (read) - TIA Portal's comparison plus a content comparison of both versions' documents
  (`LibraryDocumentComparer`: identical, different with the first line, or on one side only); in a global library, or for a
  faceplate, `contentIdentical` is null and `contentNote` gives TIA Portal's refusal.
- `UpdateGlobalLibraryTypes` - new released versions to a global library that holds the type; refused when it lacks the type,
  holds a version the project never had (by GUID), has nothing new, or a new version depends on a version it lacks
  (`GlobalLibraryUpdateRules`). Archive, save and close as `PublishLibraryTypes`.
- `ArchiveGlobalLibrary` and `RetrieveGlobalLibrary` - archive opened read-only (works), retrieve into an empty folder only.
- `GetLibraryTypes` lists every type folder (`folders`, empty ones too); `CreateLibraryTypeFolder`.
- `DeleteMasterCopy` and `DeleteMasterCopyFolder` (empty only) - new target family `master-copy-delete/<path>`, archive of the
  saved project first. `ChangeTarget` split into a partial `ChangeTarget.Library.cs` (it went past 300 lines).

**Second review (same day), fixed:** `UpdatePlcLibraryInstances` moved the test instance of a version in work onto an older
released version (now refused, `LibraryInstanceRules.RequireNoneInWork`); a compile failing after the move left the instances
moved (now put back); a failed re-creation of a deleted instance was reported as "every instance is back" and a refusal of the
server's own inside the loop skipped the put-back (both now reported and undone). The `master-copy-delete/` target is spelled
as the deletion reads the path, so `Protected / FB_Motor` no longer steps around a deny rule on `Protected/*`. The unused
`LibraryInstanceRules.VersionsToMove` was removed.

**Tests:** Governance **1408** passed, 2 skipped (23 new: `GlobalLibraryUpdateRulesTests` 8, `LibraryDocumentComparerTests` 4,
`LibraryInstanceRulesTests` 5, two `MasterCopyRules`, four `ChangeTargetLibrary`). Against TIA Portal V21:
`Test80LibraryClosing` 12/12, `Test82LibraryFiles` 8/8, `Test81LibraryWorkflow` 3/3 (the done criterion: a block type created,
released, published to a new global library, given a version in work through its instance, its content written, released,
brought to the global library, then in a fresh project copied from it, instantiated on 0.0.2 and compared, through the MCP tools
alone; and a global library's comparison noting why it has no content), `Test16GuardedWrites` 119/119 (nine new
refusals). Build: 0 warnings.

**Still open:** master copies of the other source kinds (block and tag table groups, devices) are measured and not built, as
the names inside a group master copy are not in its description and TIA Portal's refusal over a held name says nothing;
moving a function block's instances (instance DBs not measured); a type created straight into a library folder.

### `GoOnline` is back, through PLCSIM: it was the legacy communication - 2026-11-22, branch `work/v21-go-online`

Point 5. The crash of 2026-11-14 is explained and avoided. Measured on V21 in a throw-away run of the fixture's CPU 1511 in
PLCSIM Advanced (TCP/IP mode), moved to `192.168.0.7` so a person's instance at `.1` is left alone, after a download:

- `OnlineProvider.Configuration` is a `ConnectionConfiguration` with **`EnableLegacyCommunication`, true by default**. With it
  true, `GoOnline()` killed TIA Portal on its first call (reproduced again today) and, called a second time in a session that
  had already been online, was refused with "The connection cannot be established". **With it false, `GoOnline()` returned
  `Online`, every time** (three runs), and `GoOffline()` brought it back; setting it true again while online changed nothing
  about the state. The suspicion of 2026-11-14, the TLS certificate trust, was not it.
- The configuration offers every PC interface and does not say which one is selected (`IsConfigured` only), so the tool
  chooses and applies the PLCSIM Virtual Ethernet Adapter itself - its target interface, else its subnet address - and refuses
  when there is none (`PcInterfaceRule.IsSimulation`): going online is PLCSIM only.
- `OnlineProvider` also has `GoOnline(ConfigurationAddress)`, `SetPlcMasterSecret` and `ResetPlcMasterSecret`; the master secret
  call failed with no message on a CPU added through Openness and is not what this needed. Not used.
- A CPU 1511 added through Openness on V21 does **not** compile its hardware, so cannot be downloaded: it demands a password for
  the PLC's confidential configuration data and a communication certificate (and an access-level password). The fixture's CPU
  compiles and downloads, which is why the tests use it. How to set those up through Openness is not measured.

**`GoOnline`** (tool and `Portal.GoOnline`): applies the PLCSIM interface, sets `EnableLegacyCommunication` false on the online
connection and leaves it so (the safer setting), goes online, answers the state; already online answers the state. Governed like
every state change (`Test16GuardedWrites`). `Test79GoOnline` (3, with its own PLCSIM instance): online and offline again, online
twice, and an export refused while online and allowed after. Taking the line that sets the property out makes the first fail.

Not measured: a CPU other than an S7-1500 (an older one may speak only legacy communication, which this turns off), a real
controller (never reached by this tool), what the online connection allows besides exports and imports being refused.

### Editing one member of a global DB: what importing it back does - 2026-11-22, branch `work/v21-db-member-edits`

Point 6, second half. Measured on V21 in a throw-away project: a 1511 with a global DB `Cell` (number 10, optimized; an
`Int`, a `Real`, a `Bool` and a `String[10]`, each with a start value) and an SCL FC reading two of its members. The DB is
exported, one member changed in the XML, and imported again through `ImportBlock` with no Override flag (an existing DB of
the name is replaced).

- **Number, name and the other members' start values are kept**, as long as they are in the XML that is imported: changing
  `Count`'s start value from 5 to 9 and adding `Extra` (start 7) came back exactly so, number still 10.
- **The DB is a new object**: its creation date changes, and it is **inconsistent until the software is compiled** - so is
  every block that uses it (`UseCell`). An export then fails with "Block is inconsistent"; compile first.
- **Removing a member a block reads is not refused**: the import succeeds, and the compile reports
  `Tag "Cell".Count not defined` in the block that reads it. Cross references list a block as using the DB, with a line
  and column but not the member, so which member is read cannot be told from them.
- **Not measured:** the values a DB holds in a CPU. Importing recreates the block, and what a download does with the actual
  values of a DB whose structure changed is TIA Portal's rule, to be measured with PLCSIM Advanced; structs, arrays and UDT
  members; renaming a member (it reads as a removal plus an addition, so it breaks the same references).

So the editor exports first, checks the compile after the import, and puts the DB back from its export when the compile
finds more errors than before.

**`EditDbMembers`**, built on that: `{ block, remove: [names], set: [{ name, dataType?, startValue? }], add: [{ name, dataType,
startValue? }] }`. `DbMemberEditReader` and `DbMemberXml` (portable, 22 governance tests) read the JSON and change the exported
XML - a member is named once, case aside; a new data type with no start value drops the old one; a struct, or an array with
start values per element, is refused. `Portal.EditDbMembers` backs the program up, exports the block, compiles for the errors
before, imports the changed block, compiles again, and imports the original back when the errors went up or TIA Portal refused
it (`edit-db/original` and `edit-db/changed` stay in the backup folder). Governed like every write
(`Test16GuardedWrites`); `Test78DbMemberEdits` (4): a changed start value and an added member keep the number and the other
values; removing a member a block reads is undone and refused; a member that is not there, and a type that does not exist,
change nothing. Taking the undo out makes the removal test fail, which is how it was checked.

Not done: comments on members; members inside a struct; what a download does with the values a CPU holds.

### Code review of 2026-11-22 on `work/v21-unified-scripts`, and what it fixed

`/code-review high` over the branch found one important fault and eight smaller ones.

- **The review's important finding did not hold, as measured the same day.** It said `DrawUnifiedScreen` writes TIA
  Portal's default over a screen's own global definitions when no drawn item has an event. It never gets that far: the
  backup does not keep a screen's own `EventHandlers`, so `UnifiedBackupCheck` refuses the redraw before it deletes or
  writes anything (`Test77UnifiedScreenOwnEvents`, which creates the handler through Openness, the description having no
  events of a screen's own). What was changed anyway is harmless and kept: the area is written only when an item holds an
  event (`UnifiedScreenGlobals.HoldsEvents`, as `EditUnifiedScreen` already did), with four governance tests. The
  Openness test checks the refusal and that the definitions stay, not the rule; the test project now references the
  Openness packages, to set up state the MCP tools cannot write.
- **Fixed: `UnifiedScreenEditor` was 302 lines**, over the 300 the class limit allows; reading the existing globals moved
  to `UnifiedExistingGlobals` (287 lines now).
- **Open, smaller:** the undo of a removed tag in `EditTagTable` restores only name, type, address and comment, not Retain,
  Accessible or the other flags; `EditTagTable` refuses addresses with `:P` (peripheral), which TIA Portal may accept -
  measure first; a refused `WriteUnifiedScriptModule` leaves a backup entry; `CheckUnifiedScripts` exports the modules on
  every call and fails whole if one export fails; the module-call rules can error on valid code (an arrow function's
  parameter, a non-exported `const` function); a multi-line `import` in given globals leaves its tail behind;
  `UnifiedScratchScreen` may throw on dispose when the HMI had no start screen; `callModule` refuses a module name with a
  hyphen or space.
- 1365 governance tests, 133 Spec and 33 OpcUa pass; the server builds with 0 warnings. The Openness tests were not run
  after the fixes.

### WinCC Unified scripts on V21: module calls, shared definitions, value functions — 2026-11-18/19, branch `work/v21-unified-scripts`

Point 3 of the plan. `Test60`, `Test52` and `Test46` (modules, script checks, events) pass on V21 as they were (24 of 24).
Measured on V21 first, then built:

- **TIA Portal compiles broken calls into modules without a word.** A module `Lib` exporting `f`, and buttons calling
  `Lib.g(1)`, `Nope.f(1)` and `f(1)`: the HMI compiled with no error and no warning about any of them. The V21 help says a
  module is reached only through `import * as alias from 'Module';` in the global definitions, then `alias.f()` - so
  `Lib.f()` without the import is undefined in runtime too. `CheckUnifiedScripts` now reads the imports
  (`UnifiedScriptImports`) and the modules' functions (`UnifiedScriptExports`: every top-level function, as TIA Portal
  exports them all) and finds `missing-module-function`, `module-not-imported` and, as a warning, `missing-module`; without
  a screen named it checks the modules' own code too, and `WriteUnifiedScriptModule` checks a module's calls into the others.
- **A screen has one global definition area per script context, not one per item.** Two buttons given `let a = 1;` and
  `let b = 2;` both read back `let b = 2;`; a button drawn after with none wiped the area for all; script animations share
  theirs the same way. So `DrawUnifiedScreen` had been keeping only the last item's definitions, without a word. Now
  `UnifiedScreenGlobals` merges a screen's definitions - those already there first, each part once - and every event and
  script animation is written with the whole; `EditUnifiedScreen` merges with what the screen has.
- **Writing a module to an HMI with no screen broke its compile.** The syntax check's throw-away screen, the first of the
  HMI, became its start screen, and its deletion left "The object 'TiaMcp_ModuleCheck_…' at the 'Start screen' property does
  not exist". `UnifiedScratchScreen` puts the start screen back.
- **New event functions:** `increaseValue`, `decreaseValue` (tag and step), `invertBit`, and `callModule` (module, call,
  arguments), which writes the import into the event's global definitions and the call as the help shows.
- **The test suite starts its own TIA Portal** (`Portal.StartPortal`) instead of refusing to run while one is open - it used
  to, to avoid attaching to a person's session; now it never attaches. `Test1Portal`, which tests attaching, waits when
  another TIA Portal runs. Probes use the same.

- **With an `import` in a screen's global definitions, a syntax check ends TIA Portal's session** (measured 2026-11-19,
  with a module in the HMI: "Error when calling method 'SyntaxCheck'", already on the first check; with the area at its
  default, two checks in a row pass). So every script is checked with the imports left out, and the area is written
  whole once, after the items are drawn; the backup check of a screen holding an import skips the syntax check.
  Two bugs hid this for a day: the regex that leaves the imports out held a backspace instead of `\b`, and matched
  nothing; and `new object[] { screen }.Concat(items)` bound to an overload that appends the collection as one element,
  so writing the area at the end found no item - now `Enumerable.Concat` by name.

`Test75UnifiedScriptCalls` 8/8; `Test16`, `Test44`, `Test46`, `Test47`, `Test52`, `Test60`, `Test74` and `Test76` pass
(163 of 164 before the `Test76` fix below; that one since).

Not measured: that a module function called this way runs in runtime (it needs the runtime open; with the Custom Web
Controls' runtime check, a session at the screen).

### Changing single rows of a PLC tag table — 2026-11-19, branch `work/v21-table-and-db-rows`

Point 6 of the plan. **`EditTagTable`**: `{ table, remove: [names], set: [{ name, dataType?, address?, comment? }], add:
[{ name, dataType, address, comment? }] }` - remove, change in place only what is given, add; every other row is left as
it is. A tag is named once (case aside); every tag named is checked to be there, or not there for `add`; the program's
tag tables are exported to the backup registry; if TIA Portal refuses a step, what was done is undone - a tag deleted is
created again as it was. Comments go in the editing language; an empty comment clears it.

**Measured 2026-11-19 on V21: `PlcTagTable.Tags.Create` takes any text as an address** - `nonsense`, `%Q0.8`, `%M0.0.0`,
`%DB1.DBX0.0`, `%Q9999999.9` - and a name holding a quote; what it refuses is a name another table of the program has.
So `TagTableEditReader` checks the address itself: an input, output or memory bit (0 to 7), byte, word, double word or
long word, upper-cased. `CreateTag` does not check it yet. Governance tests for the reader, `Test76TagTableEdits` (4) and
a `Test16GuardedWrites` refusal pass.

Editing single members of a global DB was done afterwards (`EditDbMembers`, above), and point 5, GoOnline, too.

### PEEK and POKE measured, and checked when SCL is written — 2026-11-18, branch `work/v21-peek-poke`

Point 4 of the plan. `docs/PEEK-POKE.md` was written offline on 2026-11-16; its measurements M1-M12 and M14 now ran on
V21 and PLCSIM Advanced V8 (a 1511 in TCP/IP mode, a 1214C for compile-only checks), and the results table there replaces
the inferences. What matters most: a `PEEK` of an **optimized DB by number compiles and reads 0** with ENO FALSE; every
access error tried (missing DB, past the end, DB number with the M area) returns 0 with **ENO FALSE, `GET_ERR_ID` 0, and
the CPU stays in RUN**; only the low 16 bits of `BYTEOFFSET` count; the help's `POKE` with `BITOFFSET` does not compile.

`WriteScl` now reports those calls, after writing, in `meta.memoryAccess` and its message
(`SclMemoryAccessRules`, `Portal.CheckSclMemoryAccess`): errors for an unknown area, a DB number with a non-DB area and
an optimized DB by number (the program's optimized DBs read through `FindBlocks`); warnings for an offset past 65535, a
`POKE` to outputs, and a block that reads `GET_ERR_ID` but not ENO. Constants only: a variable offset is not guessed at.
It warns, it does not refuse: a failure to read the project is reported in `meta.memoryAccessCheckFailed`, never as a
failed write, and the project is read only when the source calls PEEK or POKE. Literals alone are judged (`16#`, `2#`,
`8#`, typed), never an expression holding one; comments and strings are skipped; `POKE_BLK` is judged on both sides;
`GET_ERR_ID` counts only in the block that calls it, and a nested call's arguments are not the outer call's. Findings
are structured in `meta.memoryAccess` (rule, isError, line, message). 1321 governance tests pass; no Openness test covers
the `WriteScl` path yet. Open, from the two reviews:

- In Workshop Mode the findings come after the write, so the plan a supervisor confirms does not show them; all but the
  optimized-DB rule could run before, from the text.
- A constant `DBNUMBER` naming a DB that does not exist (measured M6: fails quietly) is not reported yet; the blocks are
  already enumerated, so it is a cheap rule to add.
- The peripheral areas: `PEEK` of 16#2 and `POKE` to 16#1, and 16#1 on an S7-1200, compile (M8); what they do at run
  time is not measured, and no rule warns about them.
- Every DB's `MemoryLayout` is read when the source calls PEEK or POKE; only the numbers named as constants need it.

Not measured: M13 (needs TIA Portal's window); run-time behaviour of the I/O areas on an S7-1200 (PLCSIM Advanced has no 1200).

### Changing some items of a Unified screen — 2026-11-17, branch `work/v21-unified-screen-edit`

Point 2f of the plan. `DrawUnifiedScreen` deletes every item and draws the description, so adding one button meant
describing the whole screen, and a screen holding a faceplate or a Custom Web Control - which it cannot draw back - could
not be changed by it at all (found using the MCP after the V21 migration).

- **`EditUnifiedScreen`**: `{ screen, properties, remove: [names], set: [{ name, properties }], draw: [items] }`. `set`
  changes properties in place and the item keeps its place among the others - a faceplate or a Custom Web Control too;
  `draw` adds an item, or replaces the one of its name, written exactly as in `DrawUnifiedScreen` (the same reader);
  `remove` deletes. An item is named in one list at most, case aside. Every other item is left as it is.
- Checked before anything changes: the items there, every property against its type, HMI tags and text lists; a `set`
  on a property a tag or an animation drives is refused (it would change nothing in runtime). The backup is what each
  undo needs: an item removed or replaced, read as `GetUnifiedScreen` reads it and checked to draw back (removing a
  faceplate is refused); a property set in place, its value before (`UnifiedScreenEditValues`). Then scripts and
  animations are rehearsed on a throw-away screen.
- Each step done puts its undo on a list (`UnifiedRollback.UndoChanges`, as the other Unified writers): when TIA Portal
  refuses a later step, only what was done is undone - a property gets its value back in place, an item drawn is deleted,
  an item removed or replaced is drawn back on top of the others (Openness places no item below another), which the
  refusal says.
- Measured on V21: TIA Portal refuses an item name like `Bad/Name"&?` only when the item is created, which is how the undo
  is tested; with the undo taken out, that test fails (two items left of three). An empty tooltip written back reads as
  the rich text `<body><p/></body>`, not as nothing.
- Two review rounds (`/code-review high`, twenty findings, all fixed): among them, a screen in a group is refused as for a
  drawing (the rehearsal holds its screen under the name), an unreadable property elsewhere no longer refuses the edit, a
  blank name in `draw` no longer becomes `Button_1` and replaces it, a refusal names the item and property, and the
  shared guards say "Nothing was changed" rather than "Nothing was drawn".

**Tests:** Governance **1297** (`UnifiedScreenEditReaderTests` 20); `Test74UnifiedScreenEdits` **11 of 11**; `Test44`,
`Test49` and `Test16` pass with the shared checks. Build: 0 warnings.

### WinCC Unified Custom Web Controls: a catalogue, install, place — 2026-11-15, branch `work/v21-custom-web-controls`

Stacked on `work/v21-library-maintenance`; point 2 of the plan, part two. Measured first on copies of a class project: a pilot light written from scratch as a Custom
Web Control (CWC) - a zip of `manifest.json`, `control/index.html` and WebCC - put in `UserFiles\CustomControls\{GUID}.zip`
was recognised once the project was opened again (**not** while it stayed open), placed by its manifest name (its GUID is
refused), drawn as its real page in the screen editor, bound on its interface property, compiled with no error, and in
runtime a click fired its event, whose script toggled a tag the lamp showed again.

- **`GetCustomWebControlCatalog`**: seven ready-made, animated controls in one dark industrial style - `PilotLight` (glows,
  blinks on alarm), `Motor` (fan speed follows Speed), `Tank` (moving surface, high and low limits), `Valve` (actuator turns),
  `Gauge` (needle over green, amber and red bands), `Conveyor` (belt both ways), `PushButton` (Pressed/Released, lamp).
  Embedded as JSON plus `.html`, `.css` and `.js`, read by the same reader as an author's control.
- **`InstallCustomWebControl`**: a catalogue control or one's own definition (properties boolean, string, number, integer,
  colour; events; markup, style and a script defining `render(p)`, with `TiaStation.color/bool/number/fire` helpers). The
  GUID comes from the name, so installing again replaces. WebCC is taken from the local TIA Portal (`Data\Hmi\CustomControls`),
  never shipped. In the server's own TIA Portal the saved project is closed and opened again; in a TIA Portal with a window it
  is not, and the answer says to reopen it there. Target `custom-web-controls/<control name>`.
- **`PlaceCustomWebControls`**: size (the placement's or the manifest's; TIA Portal's own is 640 x 320 with a title bar) and
  `WindowFlags` none, fixed values converted by the manifest's kind, tags on the interface property, event scripts; every
  name and every tag's root checked first (TIA Portal finds a missing tag only at compile time), all or none.
  **`GetCustomWebControls`** lists what the project has.
- Looked at outside TIA Portal too: each catalogue page rendered with a WebCC stand-in in a separate headless Chrome, which
  is how the gauge's faint needle and the motor's "100 %" on fault were found and fixed.

**Review** (`/code-review high`, ten findings, all fixed): installing a control has its own target,
**`custom-web-controls`** (a policy allowing `project`, which saving needs, must not let a session put script into the HMI),
and deleting or discarding from a library type has **`library-delete/<type>`** (a rule to edit and release a faceplate must not
delete it); a reopen that fails says the package is in and how to open the project again; a locked or damaged package is
listed as unreadable instead of failing the list, and why WebCC could not be read is reported; a property named twice in the
placement is refused; a control installed by somebody else can be placed whatever its naming; the tag root uses the
faceplates' rule; only TIA Portal's "cannot be deleted" refusals become an invalid state; the gauge compares the value with
the limits themselves.

**Second review round, security** (ten findings, nine fixed; the first of them later undone, see the runtime check): every
generated page declared a **Content-Security-Policy** keeping the control inside its own package; the
install target is **`custom-web-controls/<control name>`**, so a rule can allow the catalogue (`custom-web-controls/TiaStation.*`)
and not a written definition, and the plan says which it is with a fingerprint of the page; cleaning up with
`deleteUnusedTypes` needs **`library-cleanup/types`**; a name another package already declares is refused, and placing a name
two packages declare is refused; markup, style and script may not hold what would swallow the page's own scripts (raw-text
elements, comments, script tags); `__proto__`, `constructor` and the like are refused as names; WebCC is taken only from
`control/libs` or `control/static` of a package under the TIA Portal folder that holds `PublicAPI`, never higher up; a package
is written to a temporary file and moved into place, and never through a junction; a manifest or library in a package is
read only up to a limit.

**Runtime check, 2026-11-15/16 - solved: the seven catalogue controls draw.** Installed and placed on a copy with this
branch's own code (`Portal` loaded from the build), the HMI compiled with 0 errors and 0 warnings, and the first build of
the seven drew **blank** in the screen editor and in runtime. That build declared a Content-Security-Policy and carried the
WebCC copy of AuditViewer's `control/static`; the current one does neither, and fresh items of all seven draw in the
editor - pilot lit, motor, valve, tank at 65 %, gauge at 78, conveyor, push button. The two causes were changed together
and are not told apart, so both stay out. Not the cause, each measured with a variant drawn beside the others: the zip
entries' external attributes (0 here, `0x81b60000` in the pilot) and the icon - a package without either draws.

Measured on the way: **a package replaced under items already placed breaks the HMI's compile** - each such item fails with
"'<item>' and its ZIP file '{GUID}' do not match. Update "My controls" in the "Toolbox" task card using the "Refresh" button
and recompile the device." The earlier "still blank" readings after each fix were those stale items, not the fixed
packages. `InstallCustomWebControl` **does** replace a control of the same name (same package id), and its description says
that items already placed then fail the compile until "My controls" is refreshed in the toolbox, by hand: whether a control
is in use is on the screens, which the install does not read.

The Content-Security-Policy of the security round is **taken out**: it is replaced by a check of what an author writes - no
address with a scheme or `//`, no `fetch`, `XMLHttpRequest`, `WebSocket`, `sendBeacon`, `@import`, `import(` or browser
storage - stated in `CustomWebControlRules` as a guard against a plain reach-out, not against one built to hide.

**Third and fourth review rounds, 2026-11-16** (`/code-review high` twice, twenty findings, all fixed):
- *Security:* a written definition may not be named under `TiaStation.` - a rule allowing
  `custom-web-controls/TiaStation.*` means the catalogue, and the name gives the package id, so it could have replaced a
  catalogue control with its own script; WebCC is read only from `control/libs` or `control/static` (the one reading
  method refuses any other path); an event's arguments named twice are refused; `render` must be defined, not just named.
- *Errors:* a reopen that returns false says the project is closed and how to open it. A control newer than the open
  project is refused with "close the project and open it again", not a null reference. An event script is syntax-checked
  where it is written (the setter takes broken JavaScript without a word) and a broken one undoes the placement.
- *Smaller:* a bound tag is written trimmed, as checked; tags are looked up one by one rather than every HMI tag read; a
  placement finds a control whatever the case of its name; one screen backup (`UnifiedScreenBackup`) for faceplates and
  controls instead of two copies.
- The library tools' findings of these rounds are under "Keeping the project library tidy".

**Tests:** Governance **1277**; `Test72`, `Test73` (8) and all of `Test16` **127 of 127** after the fourth round. Build: 0
warnings.

### Keeping the project library tidy — 2026-11-15, branch `work/v21-library-maintenance`

On `main` after the connections between PLCs; point 2 of the plan (libraries, faceplates, Custom Web Controls), part one. Measured on
a copy of a class project with six types (a block, a UDT, four faceplates) before building:

- **`GetLibraryTypeUsage`** reads `ProjectLibrary.UpdateCheck(project, ReportOutOfDateAndUpToDate)`: every instance of every
  type, with device, path, the version it shows and TIA Portal's status. It reaches **WinCC Unified faceplates** as well as
  PLC blocks and data types; `LibraryTypeVersion.FindInstances` takes only a PLC program or a classic HMI.
- **`DiscardLibraryTypeEdit`**, **`SetDefaultLibraryTypeVersion`**, **`DeleteLibraryTypeVersion`**, **`DeleteLibraryType`**
  (`library-delete/<type>`; choosing the default `library/<type>`) and **`CleanUpProjectLibrary`** (`library-cleanup`, the whole project library). TIA Portal refuses to delete the
  default version, a version other types depend on, and a type with instances; `LibraryVersionRules` (Portable) refuses the
  first, a version in work and a type's only version before anything else, naming the tool to use instead.
  `CleanUpLibrary(PreserveDefaultVersionOfUnusedTypes)` removed five of six versions of each faceplate on the copy; the
  answer names every version removed.
- **Backup is an archive of the project**, as a faceplate's content has no export. `Project.Archive` refuses a project with
  unsaved changes, so the tools that delete or discard refuse one too ("save it first (SaveProject)"), before anything is
  touched. Choosing the default keeps the type's description, as choosing again undoes it.

Also measured, while fixing the review: TIA Portal refuses to delete a type with a version in work, and **discarding a
type's only version, in work, removes the type** (a faceplate never released). `DeleteLibraryType` refuses the first and
points to `DiscardLibraryTypeEdit`, which says in its answer when the type went too.

**Review** (`/code-review high`, ten findings, eight fixed): `DeleteLibraryType` no longer reads the type after deleting it
(it reported a done delete as failed); the clean-up has its own target, **`library-cleanup`**, as a policy allowing
`library` only lets types be added; a type's only version is sent to `DeleteLibraryType`, not to choosing another default;
only TIA Portal's "cannot be ..." refusals become an invalid state; the usage reader lets the nearer level win and takes as
status only a level with a status part. Left: the backup folder is allocated before the policy decides (so in every tool of
the repository), and the clean-up archives even when nothing turns out unused.

**Later review rounds, 2026-11-16:** TIA Portal's refusals to delete are recognised by their exception type, not by the
English words - TIA Portal answers in its user interface language - and only around the deletes, where they were measured;
discarding, choosing the default and cleaning up report any failure as an operation failure. The only released version
beside one in work is sent to release or discard it, not to choosing a default that does not exist. The usage report gives
each instance's own name; the targets are passed by each tool, not chosen by comparing its name; one local-project guard
instead of three copies.

**Tests:** Governance **1203** (`LibraryVersionRulesTests` 12, one `ChangeTargetLibraryTests`); `Test72LibraryMaintenance`
13 of 13 and five `Test16` refusals (a policy allowing `library` and one type does not let the clean-up through). Build: 0
warnings. Next: Custom Web Controls (generate, install, place, bind), then the faceplate templates.

### Connections between PLCs, and PUT/GET — 2026-11-15, branch `work/v21-plc-connections`

Stacked on `work/v21-ip-settings`. Measured first on a new project in `%TEMP%\tiaprobe` (a CPU 1511-1 PN V4.0 and a CPU
1215C V4.7 on one subnet), then built:

- **`CreatePlcConnection`** (S7, TCP, ISO-on-TCP) and **`GetPlcConnections`**. New in V21's Openness:
  `CommunicationManagement.Connections.Create<S7Connection|TcpConnection|IsoOnTcpConnection>(localNode, partnerCpu, partnerNode)`.
  The first S7 one is `S7_Connection_1`, ID 100 at both ends, TSAP `SIMATIC-ACC10001`, the local CPU establishing it; TCP and
  ISO-on-TCP come out as 101 and 102 (port 2000, TSAP `TCP-1`). The partner lists it with the ends swapped. Both stations
  compile with 0 errors once their passwords are dealt with (`SetPlcFullAccess`). SCL calling `PUT`, `GET`, `BSEND` and `BRCV`
  with `ID := W#16#100` compiles 0/0 on the 1511 — `LEN` of BSEND and BRCV is in/out and needs a variable, not a literal.
  A second connection between the same PLCs is allowed (a program may use several); the same PLC at both ends is refused; a
  connection TIA Portal reports invalid is said so in the answer. The connection lookup, the shared subnet and the same-item
  check are shared with `CreateHmiConnection`.
- **PUT/GET**: on an S7-1500 it is the CPU attribute `ProtectionEnablePutGetCommunication`, which **only appears after the
  confidential data is unprotected**; `SetDeviceParameter` already writes it (description updated). An **S7-1200 V4.7 gives
  Openness 31 attributes**: no PUT/GET, clock or system memory, cycle time — "not supported" when named, and absent from the
  CAx (AML) export too. A master copy carries them (measured on the 1511: PUT/GET, clock memory and a 200 ms cycle survived
  `MasterCopies.Create` + `Devices.CreateFrom`), so a 1200 prepared once by hand and kept as a master copy is the route.
- **Trap:** `SystemRole.GetAssignedSystemDeviceFunctionRights(UmacDevice)` **kills TIA Portal V21**. Not used anywhere.

**Review** (`/code-review high` over both branches, ten findings, all fixed): the mask and router findings are in the entry
below; here, the invalid-connection warning, the code shared with the HMI connection, and the new tests marked inconclusive on
a V20 build.

**Tests:** Governance **1189** (36 new: `PlcConnectionKindsTests`, `IpSettingsRuleTests`); `Test70PlcConnections` (12),
`Test71IpSettings` (5), `Test16GuardedWrites` (three new refusals: a policy allowing only one of the PLCs is refused on the
partner) and `Test66HmiConnections` all pass. Build: 0 warnings. Next: point 2 of the plan, libraries, faceplates and Custom
Web Controls (CWC measured 2026-11-15: made, placed, bound and clicked in Unified runtime).

### A node's subnet mask and router — 2026-11-15, branch `work/v21-ip-settings`

Stacked on `work/v21-vci-and-git`. Measured on a new project in `%TEMP%\tiaprobe` (a CPU 1511-1 PN V4.0 and a CPU 1215C
V4.7 on one subnet): a node's `SubnetMask`, `UseRouter` and `RouterAddress` are writable and read back as written.

- **`SetIpSettings`** sets both. `IpSettingsRule` (Portable) refuses a mask that is not ones then zeros, a /31 or /32, and a
  router outside the node's subnet, equal to the node, or on the subnet's network or broadcast address — TIA Portal stores a
  router outside the subnet without complaint, and the PLC never reaches it. Everything is checked before anything is
  recorded; then the network and the node's own attributes are recorded (the network record has no masks), and a refusal
  part-way puts back what had been written. A node with no address in the project is `InvalidState`.

**Tests:** Governance (`IpSettingsRuleTests`), `Test71IpSettings` 5 of 5 and a `Test16` refusal. A `/code-review high` run
over this and the connections between PLCs that follow found ten things, all fixed. Build: 0 warnings.

### Code review of the branch, its fixes, and GoOnline taken out — 2026-11-14, branch `work/v21-vci-and-git`

A `/code-review high` of everything new on `work/v21-remeasure` found ten things; all are fixed:

- **The Anonymous user reaches the whole project.** Giving an S7-1200 full access activates the project's Anonymous user with
  PLC administrator, which reaches every PLC on users and roles. `SetPlcFullAccess`, and `AddDevice` in Study Mode, now need the
  policy to allow `project` as well as the PLC (`Test16`: a policy allowing only the PLC is refused on the project).
- **PLCs were unprotected before the users-and-roles checks.** What granting needs (the UMAC service, the `PLCAdministrator`
  role, a backup folder) is now found before any PLC is touched (`AnonymousUserAccess.Require`), and a grant failing afterwards
  names the PLCs already opened. Not covered by a test: it needs a project without users and roles.
- **Git ran in a folder a project names.** A repository's own settings can make Git run a program (`core.fsmonitor` on every
  status, a filter on every add, a hook on every commit). `GitRepositorySafety` refuses any local setting outside a short list
  (what `git init`, `git remote add` and an identity write), any hook that is not a `.sample`, and a `.git` file pointing
  elsewhere — checked on every call. Patch folders and files must be full paths (`GitInput.RequireFullPath`).
- **Table rows that do not fit their address.** Values are checked against the width (byte, word, double word), and Float takes
  a double word only, so TIA Portal is never left to drop a row after the table's earlier rows are gone.
- `CreateWatchTable` and `ImportWatchTables` now also refuse clearly while online (the check moved into the shared method);
  `GetPcInterfaces` answers on a machine without PLCSIM Advanced; a VCI root given with a closing separator no longer breaks
  `GetVciStatus` (`VciWorkspacePath.RelativeFolder`); `STATUS.md` and `PlcAccessReport.cs` were re-encoded.

**`GoOnline` crashed TIA Portal, and is taken out.** Its first real run, once no PLCSIM instance of the user's was in the way:
after a download to a CPU 1511 in PLCSIM Advanced (TCP/IP mode), `ApplyConfiguration` on "Siemens PLCSIM Virtual Ethernet
Adapter" → `1 X1` returned, and `OnlineProvider.GoOnline()` killed TIA Portal — twice, reproduced alone, with no `Confirmation`,
`Notification` or `Authentication` event raised first (diagnostic handlers attached, then removed). The V21 API gives `GoOnline`
no callback; only `GetFingerprintData` takes an `OnlineConfigurationDelegate`, and a `TlsVerificationConfiguration` exists, so
the suspect is the TLS certificate trust a CPU asks for — not measured. The tool, the portal method, its rule and its tests are
removed; `GoOffline` and `GetOnlineState` stay. Open: measure going online with a CPU whose secure communication is off, or
through the fingerprint delegate, before bringing it back.

**A second review round (security)** found ten more, nine fixed:

- Git is always run with `-c core.fsmonitor=false -c core.hooksPath=NUL -c submodule.recurse=false`, inherited by any Git it
  starts (measured: a failing pre-commit hook did not run with `hooksPath=NUL`); its standard input is its own and closed, as
  the server's is the MCP channel. A repository with `.git/commondir`, `.gitmodules` or `.git/modules` is refused, and
  `commit.gpgsign` and `core.symlinks` are taken only as `false` (the settings are read with `-z`, values included).
- A workspace folder Git works in must be on a local drive and not a whole drive; patch paths must be on a local drive — a
  network share would send the history off the machine and the person's credentials with it.
- A failed `git am --abort` is reported, not passed off as undone.
- The Anonymous user is given full access only in a project where nobody set users up: project users, custom roles or UMC
  users refuse it (a new project has none — `Test65`'s S7-1200 still passes).
- A Float row must fit a 32-bit REAL.
- Left: each Git operation repeats the safety check a few times (correct, slower). Not closed: a project can name any local
  folder as its workspace, so the policy entry `git/<workspace>` is what stands between it and another repository.

**Tests:** Governance 1153; the branch's Openness classes (`Test11`, `16`, `43`, `62`, `65`–`69`) **160 of 160** after the
first round, `Test11` included now that no PLCSIM instance was running; `Test16`, `Test62`, `Test65` again after the second,
116 of 116. Build: 0 warnings. Next: the commits.

### The branch's Openness tests, run against TIA Portal V21 — 2026-11-13, branch `work/v21-vci-and-git`

`Test11`, `Test16`, `Test43`, `Test62` and `Test65` to `Test69` together: **145 of 160**. The 15 failures, and what came of them:

- **`Test11` (6): not the code.** Two PLCSIM Advanced instances the user was using (PLC_1 and PLC_2, in RUN) made the runtime
  refuse its network mode ("InstanceAlreadyRunning"). They were left alone; `Test11` waits for a moment without them.
- **`Test68` (2), two findings.** A force row read back as "watch only": the reader took a value as prepared only with its box
  ticked, and the box is read-only through Openness — `WatchEntryIntention` now holds the value whenever there is one and says
  "(box not ticked)". And **a row on a data block the program does not have made TIA Portal keep none of the table's rows,
  without a word** (measured: four rows went in alone, with `%DB1.DBX0.0` none did): data block addresses are refused until
  measured on one that exists, and both tools now count the rows read back and fail when any is missing, naming the backup.
  TIA Portal writes `16#0C` back as `16#000C` on a word.
- **`Test69` (7): the workspace folder has to exist.** The probe had taken `\PLC_1\Blocks` only because its previous try had
  made the folder; on a new workspace it was "Relative Directory Path is Invalid". The exporter makes the folder first.

After the fixes: `Test68` and `Test69` **15/15**; Governance 1127. Build: 0 warnings.

### Users and roles: an S7-1200 left without passwords compiles too — 2026-11-13, branch `work/v21-hmi-and-plc-access`

Asked for by the user ("accesses"). **Measured on TIA Portal V21** on the probe project's S7-1200 V4.7: with its confidential
data unprotected, one error remained, "At least one user must have the following runtime right: Full access"; activating the
project's anonymous user (`UmacConfigurator.ActivateAnonymousUser`) and giving it the system role identified `PLCAdministrator`
(HMI, read and full access) left it at 0 errors and one warning, that this is for testing. `UmacDevice` is a service of the
station, not the PLC, and **passing a null one to UMAC took TIA Portal down** — the server never does. Role identifiers:
`PLCAdministrator`, `PLCFAdministrator`, `PLCOperator`, `HMIAdministrator`; they do not follow TIA Portal's language, names do.

**Changed:** `SetPlcFullAccess`, and `AddDevice` in Study Mode, now give the project's anonymous user that role whenever a PLC
they open has no access level of its own (`AnonymousUserAccess`), recording its state before; they answer with a
`PlcAccessReport` that says so. The anonymous user belongs to the whole project and reaches every PLC on users and roles:
both plans say so, and `AddDevice` now takes a backup directory for that record.

**Tests:** `Test65` +2 (a new S7-1200 compiles with 0 errors; an S7-1500 leaves the anonymous user alone). Governance 1125.
Build: 0 warnings. Run against TIA Portal V21 on 2026-11-14 with the rest of the V21 work: `Test62`, `Test65` and `Test66` pass.

### Git in a VCI workspace's folder: branches, commits, pull, changes as patches — 2026-11-13, branch `work/v21-vci-and-git`

Asked for by the user after VCI: branches, commits with their messages, pull, and "exporting changes and importing them".
Changes between the project and the files are `SyncVciWorkspace`'s; between copies of a repository without a server, patches.

**Nine tools,** all on the repository in a VCI workspace's folder, found from the workspace's name and never taken from the
caller: `GitStatus` and `GitLog` read; `GitInitWorkspace`, `GitCreateBranch`, `GitSwitchBranch`, `GitCommit`, `GitPull`,
`GitExportChanges` (`format-patch`) and `GitImportChanges` (`apply --check`, then `am`, aborted if it fails) are planned, decided
by the policy under `git/<workspace>` and audited; a pull also needs `git-remote/<workspace>`, a permission of its own. **No push.**

**Safety, in `TiaMcpServer.Portable/Git/`:** branch names are held to a strict subset of `check-ref-format` (no leading dash, no
`..`, no spaces or quotes), so nothing a caller writes can become another argument; a commit message goes to Git in a file
(`-F`), never on the command line; `GitRunner` runs no shell, takes the folder as the working directory, refuses any argument
that is not a single safe token, never lets Git prompt (`GIT_TERMINAL_PROMPT=0`, `GCM_INTERACTIVE=never`) and stops it after two
minutes. Switching branch, pulling and importing refuse while there are uncommitted changes; a pull is fast-forward only.
Commits carry the machine's own Git author.

**Tests:** Governance 1125 — `GitInputTests`, and `GitRepositoryTests` against real Git in temporary folders (a branch's files,
a refused switch, a patch carried to a copy and applied, a bad patch leaving the repository as it was); removing the
uncommitted-changes check made its test fail. `Test16` +7 refusals. Build: 0 warnings.

### TIA Portal's version control (VCI) — 2026-11-13, branch `work/v21-vci-and-git`

Asked for by the user: workspaces, export, import and synchronisation, and branches. **Measured on TIA Portal V21** by probes on
the probe project: `project.GetService<VersionControlInterface>().WorkspaceGroup.Workspaces.Create(name, folder)` writes
`.vci\workspace.vci.config`; a block offers SimaticML and SimaticSD files, a tag table SimaticML, the program as a whole nothing
("The Object {0} is not supported"); `Workspace.ExportObject` took the folder only **written from a leading backslash**, relative
to the root (`\PLC_1\Blocks`) — absolute was "Relative Directory Path is Invalid", bare relative "cannot be a relative path";
a block that does not compile is refused both ways out. A mapped object's status is `CompareState` and which side changed:
a file edited reads Unequal / WorkspaceFileChanged and `Synchronize(WorkspaceToProject)` brought the edit into the block; a block
edited reads Unequal / ProjectObjectChanged; a reformatted file stays Equal; synchronising an Equal one is refused.

**Five tools.** `GetVciWorkspaces` and `GetVciStatus` read. `CreateVciWorkspace`; `ExportToVciWorkspace` writes every block, PLC
data type and tag table of a program as one SimaticML file in folders mirroring the project, leaving mapped ones alone and
naming those that do not compile; `SyncVciWorkspace` copies one way **only what changed on the side being copied, and nothing
at all when any object changed on the side that would be overwritten** (`VciSyncRule`, all or nothing, undecided states refused),
with the programs exported to the backup before the project is overwritten and the program required to compile before it is
copied out. Branches are Git's, in the workspace's folder: next.

**Tests:** Governance 1085 (`VciSyncRuleTests`, `VciWorkspacePathTests`); `Test16` +3 refusals; `Test69Vci` (9). Build: 0
warnings. Run against TIA Portal V21 on 2026-11-14: `Test69` passes, once the exporter made the folder it exports to.

### Rows in the force table and in watch tables — 2026-11-13, branch `work/v21-online-and-tables`

Asked for by the user: the server knew nothing of force tables. Reading them was there (`GetWatchTables`, `GetWatchTable`);
writing a row was not, as Openness creates no row in a table.

**Measured on TIA Portal V21** by probes on a probe project (`Prot`, a new CPU 1512C, in the probe's own TIA Portal): rows go in
as an imported SimaticML document, and the one V21 exports after such an import is the shape now written — the table, and an
entry per row in `Entries` with `Address`, `DisplayFormat`, `ForceValue` (or `ModifyValue` and `ModifyTrigger`), `MonitorTrigger`
and a comment. `ForceIntention` and `ModifyIntention` are **read-only** ("The property 'ForceIntention' is read-only"), so the box
that starts forcing is ticked online in TIA Portal. TIA Portal adds `:P` to the inputs and outputs of the force table, and it
**took `%M5.0` there without a word**, although an S7-1500 forces inputs and outputs only. An import replaces every row.

**Two tools.** `WriteForceTable` replaces the force table's rows; `WriteWatchTable` writes a watch table at the program's root
with exactly the rows given, creating it or replacing its rows. Rows come as JSON (`address`, `format`, `value`, `comment`) and
are checked all or nothing by `WatchTableRowRules`, in `TiaMcpServer.Portable/WatchTables/`: absolute addresses only (`%I0.0`,
`%QW2`, `%MD4`, `%DB1.DBX0.0`, `%DB1.DBW2`; a symbolic name is not measured yet), inputs and outputs only in the force table, a
force row with a value, five display formats (Bool for a bit, DEC_signed, DEC_unsigned, Hex, Float) and values of their shape.
Every table of the program is exported to the backup first, with the document that was imported beside it; refused while TIA
Portal is online with the CPU.

**Tests:** Governance 1068 (`WatchTableRowReaderTests`, `WatchTableDocumentTests`); `Test16` +2 refusals; `Test68TableRows` (6).
Build: 0 warnings. Run against TIA Portal V21 on 2026-11-14: `Test68` passes, after the fixes the run found (data block rows refused, rows counted back).

### Going online and seeing what answers on a network — 2026-11-13, branch `work/v21-online-and-tables`

Asked for by the user: the server could not show which devices answer on a connection such as the Wi-Fi, nor go online.

**Measured on TIA Portal V21 first.** `OnlineProvider.Configuration.Modes` offered a CPU one mode, `PN/IE`, with one interface,
`PLCSIM` — in a TIA Portal without a window and, read only, in the user's own. **While any PLCSIM Advanced instance exists, even
in STOP, TIA Portal offers only PLCSIM**: with the two instances deleted (the user's leave) the same project offered "Siemens
PLCSIM Virtual Ethernet Adapter", both VMware adapters and the Wi-Fi; the disconnected Ethernet did not show. Windows had the
Siemens protocols bound to every adapter all along. A search through PLCSIM found `S7-1500 CPU:192.168.0.1`. A search through
the Wi-Fi was **not** made: Claude Code's own safety check refused it, and it waits for the user to run it on a network of her
choosing.

**Five tools.** `GetPcInterfaces` (reads TIA Portal's settings only; says how many PLCSIM instances exist, as they hide the real
adapters) and `GetOnlineState` read. `ScanAccessibleDevices` sends the discovery request "Accessible devices" sends and changes
nothing on any device, and it reaches every device on that network, so it is decided by the policy under a new target,
`network/<interface name>`, planned and audited like a write. `GoOnline` went **through PLCSIM only** (`PcInterfaceRule`) —
taken out on 2026-11-14, as it crashed TIA Portal (see the code review of 2026-11-14). `GoOffline` is
guarded too, as every tool that changes a state is. The download to PLCSIM now takes "is it PLCSIM" from the same rule.

**Tests:** Governance 1038 (`PcInterfaceRuleTests`, 11); `Test16` +3 refusals; `Test67Online` (5, none contacts a network);
`Test11` +1, going online and offline through PLCSIM after a download. Build: 0 warnings. Run against TIA Portal V21 on 2026-11-14:
`Test67` passes; the `Test11` case crashed TIA Portal in `GoOnline`, which was taken out with it (see the code review of 2026-11-14).

### Measuring V20's facts again on V21 — 2026-11-11, branch `work/v21-hmi-and-plc-access`

From `main` after PR #69. Probes outside the repository, each in a TIA Portal V21 it started itself without a window, on copies
of `HmiTemplateProject.zap21` and on a new project; nothing of the user's was opened.

- **The Openness API, V20 against V21.** Listed by reflection from both sets of assemblies: 322 types added, 16 removed (drive
  telegrams, version-control workspace mappings, `ISoftwareCompareTarget`), none of them used here. Added and of use to us:
  `HW.CommunicationConnections` (below), `PlcBlockWriteProtectionProvider`, `PlcBlock.Comment`, `Title`, `LoadMemoryLength`,
  `WorkMemoryLength` and `DownloadDate`, `HmiSoftware.HmiGraphicLists`, the alarm line and alarm indicator of WinCC Unified, and
  a download option to reinitialise data blocks or keep their values.
- **An integrated HMI connection can be made through Openness on V21.** In V20 it was made by hand, as `Partner`, `Station` and
  `Node` of a Unified connection are read-only. V21 adds `CommunicationManagement`, a service of every device item, whose
  `Connections` on the HMI runtime's item (`HMI_RT_1`) holds the integrated connection as an `HmiConnection`. Measured twice:
  in the fixture, the connection deleted and made again with `Connections.Create<HmiConnection>(localNode, plcItem, plcNode)`
  came back as `HMI_Connection_2`; in a new project, a PLC and a PC station on one subnet got `HMI_Connection_1`,
  192.168.0.2 to 192.168.0.1, `IsValid` true. Either way `HmiSoftware.Connections` lists it with driver
  `SIMATIC S7 1200/1500` and `PLC_1` as its partner. It compiles: the new project's connection error ("Invalid certificate
  configuration, please recompile your PLC") went once the PLC had a password for its confidential data and compiled.
- **A PC station with WinCC Unified PC V21 is built as on V20.** `System:Rack.PC`, the runtime
  `OrderNumber:6AV2 155-xxxxx-xxxx/21.0.1.0` plugged with an empty name in slot 1 (`HMI_RT_1`), `IE general` V8.2 in slot 2
  (`IE general_1`). `PcHmiRuntime` accepts only `/20.0.0.2`, so `AddPcStation` refuses a V21 runtime it could build.
- **A new S7-1200 V4.7 on V21 does not compile without a user holding "Full access"** ("Users and roles: At least one user must
  have the following runtime right: Full access"), after its password for confidential data; a new WinCC Unified runtime wants
  a runtime password and a start screen. Measured on a new project; projects made before carry their own settings.
- **Still true on V21:** an S7-1200 (1215C, V4.7) exposes 31 attributes and no clock or system memory
  (`ClockMemoryByte` and the rest: "not supported"); a SIMATIC SD document is exported for a block that does not compile
  (`Test33`, in the V21 run of 2026-11-11); disposing the `TiaPortal` of an instance the server started closes it (gone within
  20 s). Not measured again: that disposing a `TiaPortalProcess` closes a TIA Portal with a window, as only a window started
  for the purpose could be used; the code keeps not doing it.

**Then, the same day, the three changes the measuring made possible.**

- **`AddPcStation` takes WinCC Unified PC RT V21** (`OrderNumber:6AV2 155-xxxxx-xxxx/21.0.1.0`, `PcHmiRuntime.UnifiedPcV21`).
  The V20 runtime is still in V21's catalogue and still plugs, which is how `Test43` passed on V21 before; a class project made
  in V21 uses the V21 one. `Test43` runs both.
- **`SetPlcFullAccess`, new, and `AddDevice` doing the same to every PLC it adds.** Asked for by the user after a class
  project's PLC_2 would not compile: on V21 a new CPU 1512C-1 PN V2.9 holds `WithoutPassword` for its confidential data and
  `NoAccess` as its access level, and its hardware has three password errors. `PlcMasterSecretConfigurator.Unprotect()` and
  `PlcAccessLevelProvider.PlcProtectionAccessLevel = FullAccess` leave it compiling with two warnings — measured on a probe
  project and then on the class project's PLC_2, which compiled, downloaded to PLCSIM Advanced and ran. A PLC whose
  confidential data has a password is refused, every PLC of the item checked before any is changed; the tool records each
  PLC's parameters and protection first. **A deliberate default:** a PLC added through the server is unprotected, as the
  class works; the tool's text says it is not for a PLC running a real machine.
- **`CreateHmiConnection`, new (V21 only).** The integrated connection between a Unified HMI and a PLC on one subnet,
  proposed on the HMI and the PLC through `TargetToPropose`, the network recorded first; a second connection between the
  same two, two devices not on one subnet, and a path that is not a Unified HMI or a PLC are refused. On V20 it refuses,
  saying the connection is made by hand there.

**Tests:** `Test65PlcAccess` (9) and `Test66HmiConnections` (6) new; `Test16GuardedWrites` +3 (`SetPlcFullAccess`,
`CreateHmiConnection`, and a policy allowing only the HMI refusing on the PLC); `Test43` and `PcHmiRuntimeTests` +1 runtime.
Build: 0 warnings. Against TIA Portal V21 (2026-11-12): `Test16`, `Test43`, `Test65`, `Test66` together 99 of 105, the six
failures the new tests' own (a bare `PLC_1` where a station made by `AddDevice` names its CPU `PLC_1/PLC_1`, and a station
where a device item is taken); fixed, `Test65` and `Test66` 14/14. Governance 1027. The README's tool count (98) was already
behind and is left alone.

Code review 2026-11-12 (`/code-review high`), ten findings, all fixed: AddDevice answers that the station was added, with a
warning, when its PLC could not be opened, instead of failing a plan whose station exists; the protection check is an allow-list
(`None` and `WithoutPassword` for the confidential data, the five measured access levels) that refuses anything else, and the
remarks and tool text say an access-level password cannot be read through Openness; a failure part-way names the PLCs already
changed; each backup record is named after the PLC's whole path; `CreateHmiConnection` takes the first pair of nodes on one
subnet rather than the first node on each side, and on V20 refuses before a backup or a plan; one `EthernetNodes` walk serves it
and the template placement; `Test62` asserts a PLC protected with a password is refused. Its run found one more fact: **an
S7-1200 V4.7 has no access-level service** (its access is users and roles), so a PLC is one that protects confidential data and
the level is changed where there is one (`Test65`, a new S7-1200). After the fixes: `Test16`, `Test62`, `Test65`, `Test66`
all passing (103 of 104, then the one failure fixed and `Test62` with `Test65` 20/20).

Second review round 2026-11-12, as this lowers a PLC's protection, ten findings. Fixed: **only a PLC at `NoAccess` (as TIA
Portal creates one) or already at full access is opened** — `ReadAccess` and `HMIAccess` are levels somebody chose and are
refused; `NoAccess` behind a password set on purpose cannot be told apart through Openness, which the remarks say; **AddDevice
opens a new PLC in Study Mode only** (an exhaustive switch over the mode), and its plan says so, so the audit and a Workshop
confirmation are not blind to it; its text says an S7-1200 still needs a user with full access, made in TIA Portal; its answer
carries the changes in meta (`plcs`, or `plcAccessWarning`); a station's PLCs are all checked before any is opened; a PLC is one
with either protection service; `CreateHmiConnection` looks for the PLC's nodes in its whole station, so a CP in its rack
counts. Left, with the reason: the V20 test build (the suite's fixtures are V21 only, as its README says, so it does not run on
V20 anyway); opening the PLC in the tool rather than inside `Portal.AddDevice` (the Openness tests call `AddDevice` for the PLC
as TIA Portal creates it, which `Test65` asserts does not compile); `ProtectPlcs` keeping its own check (it protects through the
confidential-data service only, so `IsPlc`, which now accepts either service, is not its rule); the password refusal test
staying in `Test62` (only the template placement makes a password-protected PLC). Not covered by a test: the refusal of
`ReadAccess` and `HMIAccess`, as nothing in the server can set those levels. `Test65` has 9 tests.

**Next, in order:** the tests after the second round; then the rest of `mejoras` from using the server on V21 (the Unified runtime's
encrypted transfer, a start screen through `RuntimeSettings.StartScreen`, a user with full access for a new S7-1200).

### Library backups named for V21, and the HMI connection template finished on V21 — 2026-11-11, branch `work/v21-library-backup-and-template`

From `main` after PR #68.

- **A library backup had no extension on V21.** Measured: `PublishLibraryTypes` archived the library `Kit` as a file called `Kit`.
  `LibraryArchiveRule` now names it `Kit.zal21` on V21, and the archive is checked to be there before the library is written;
  V20 keeps the bare name it was measured with. `Test58` asserts the extension.
- **The HMI connection template runs on V21.** `HmiTemplateProject.zap21` was made with `RetrieveProjectWithUpgrade` and
  `ArchiveProject`, and `Test62DeviceTemplates` passes there: the placed copy keeps its integrated connection, the PLC takes its
  password from the secret store, and the devices compile.
- **The fixes listed for it before merging, done.** `CreateDevicesFromTemplate` proposes on the project and the library's folder
  through `TargetToPropose`, so a policy has to allow both, and the plan names the secret; the network is recorded right before
  the template is placed (`RecordNetworkBefore`, shared with the other network writes); the subnet is found before anything is
  placed; devices join through `SubnetConfigurator.Connect`; devices of nested groups are placed too; devices with no Ethernet
  interface and PLCs that already had a password are named in the answer; a failure is undone through `UnifiedRollback.Undo` with
  TIA Portal's own reason; an empty address no longer counts as repeated. The description no longer says nothing existing changes.

Code review 2026-11-11 (`/code-review high`), ten findings, eight fixed as above. Left: a template whose nodes arrive already on a
subnet would now be refused rather than moved (the fixture's nodes arrive unconnected, so it is not measured), and a placement
walks the project's devices about three times.

**Tests:** against TIA Portal V21, `Test16GuardedWrites`, `Test55`, `Test58`, `Test62DeviceTemplates`: 114/114. Governance 1025.
Build: 0 warnings. **Not run:** the whole Openness suite on this branch. Not covered by a test: nested groups, a device without
Ethernet and a PLC already protected, as the fixture holds none.

**Next, in order (done: merged as PR #69, and the measuring is above):** the user's commits and pull request; then measuring again on V21 what else was measured on V20.

### The repository builds for TIA Portal V21 by default — 2026-11-11, branch `work/v21-by-default`

From `main` after PR #66. The development PC moved from V20 to V21 on 2026-11-09/10 and V20 is uninstalled, so `TiaVersion`
now defaults to 21, in `Directory.Build.props` so the test project sees it too. `-p:TiaVersion=20` still builds V20.

- **A stale `TiaPortalLocation` no longer breaks the build.** The Openness package asks the registry only when that variable
  is empty, so one still naming the uninstalled V20 made 841 errors. A value holding no API for the version built is now ignored.
- **PLCSIM Advanced V8.0 is found** under `Common Files\Siemens\PLCSIMADV\API\8.0`, in the build and in `Test-Preconditions.ps1`.
- **Building without the PLCSIM API compiles**, as the project file always promised: it was 8 errors in `SimulationRuntime.cs`,
  then 7 more once those were gone, members used only with the API.
- `New-Release.ps1`, `Test-Preconditions.ps1`, `INSTALL.md`, `README.md`, `CLAUDE.md` and the project file descriptions say V21.
  Comments reading "measured on TIA Portal V20" stay: they say where it was measured, and most of it has not been measured on V21.

**Checked by building (2026-11-11):** the solution with no helper variable, with `TiaPortalLocation` still on V20; the server
without the PLCSIM API; the server for V20 against a saved copy of its API. All 0 warnings, 0 errors. `Test-Preconditions.ps1`
passes all five checks. The built server answers `initialize` and listed 134 tools, 138 with the four added below.

**Upgrading a project is now asked for by name.** Two guarded tools, `OpenProjectWithUpgrade` and `RetrieveProjectWithUpgrade`.
`OpenProject` used to call `OpenWithUpgrade`, so an `.ap20` opened on V21 became a new folder without a word; it now calls `Open`,
and `OpenProject` and `RetrieveProject` refuse an older file up front, naming the tool. Rules in `ProjectUpgradeRule`.

**Measured on TIA Portal V21 (2026-11-11, through the built server, on copies):** the three `.zap20` fixtures and a copy of a class
`.ap20` upgraded in 13 to 78 s, each original unchanged by hash. A retrieve leaves three folders in the target: the project as
extracted, `_V21` and `.backup`, named after the project inside the archive, not the archive, so `RetrieveProjectWithUpgrade` needs
an empty target. A repeat is refused, and so is an upgrade while a project is open. `OpenProject`, now on `Open`, opened an upgraded
copy and read its tree. One `Connect` from a freshly rebuilt server gave no answer in 400 s and the next took 142 s; the cause was
not established, and `INSTALL.md` names the Openness whitelist dialog as the usual one.

Code review 2026-11-11 (`/code-review high`), ten findings. Fixed: the overwrite check on a retrieve, `OpenProject` still able to
upgrade, a wrong-version result left as the current project, archives and project files accepted by each other's tool, the session
wording in a description, missing tests. Left: a leftover `.backup` folder is not refused (its contents are timestamped) and a
project at a drive root is not handled (TIA Portal keeps a project in its own folder). A V20 release needs `-TiaVersion 20` on the
check it ships, as `INSTALL.md` says.

**Archiving and libraries, the same day.** `ArchiveProject` (ROADMAP H7) writes the open project to a compressed `.zapNN`, and
`UpgradeGlobalLibrary` makes a V21 copy of an older global library, which every other library tool now refuses with its name.
Measured on V21 through the built server: TIA Portal writes an archive under exactly the name it is given and **adds no
extension**, so the rule adds `.zap21`; it refuses a 183-character archive path, so the archive is written to a short temporary
folder and moved; a library upgrade writes `<folder>_V21` and `.backup` beside the original, unchanged by hash, and when
`<folder>_V21` is already there it writes `<folder>_V21_1` without a word, so that case is refused first. `RetrieveProject` now needs
an empty target too: a V21 archive of `TestProject1` holds a project named `TestProject1_V21`, so checking a folder named after the
archive found nothing.

**The fixtures are V21 now**, made with these tools: `TestProject1.zap21`, `UnifiedProject.zap21`, `FaceplateProject.zap21`
(each upgraded, archived without restorable data, and retrieved back to check) and `FaceplateLibrary.zip` (the upgraded library).
`TestProject1.zap20` and `FaceplateLibraryV20.zip` stay as the only proofs of an upgrade. The two other `.zap20` are gone.

**Tests:** Governance 1010, Spec 133, OpcUa 33, TIA Portal not needed. **The Openness suite ran on V21 for the first time
(2026-11-11, 45 min): 580 passed, 33 failed, 4 skipped as before.** Not measured: `Open` on a project from an earlier update of
V21, and whether unsaved changes go into an archive. No automated test builds the server without PLCSIM.

The 33 failures, by cause:

- **13, the 143-character path limit.** V21 adds `_V21` to the project and library folders, and the suite's working folders
  (`%TEMP%\TiaMcpServer.Test\<guid>\<guid>\...`) now pass 143: `Test41`, `Test55`, `Test63`, `Test64`. A fault of the suite's paths.
- **7, inconsistent blocks.** The fixtures were archived with restorable data discarded, after an upgrade, and nothing compiled them,
  so `ExportBlock` refuses (`Test4`, `Test5`, `Test36`). A fault of the fixtures: compile, then archive.
- **4, simulation support.** `IsSimulationDuringBlockCompilationEnabled` is no longer an attribute of the project in V21; the V21
  documentation puts it on `PlcSimulationSettingsProvider` (`Test11`, `Test20`). **`EnableSimulationSupport` is broken on V21.**
- **4, a new library version from a document.** V21 refuses `LibraryTypeVersionComposition.CreateFromDocuments` with "an object with
  the name ... already exists in the plc" where V20 moved the instance (`Test61`). **`CreateLibraryTypeVersionFromDocument` is
  broken on V21.**
- **3, a toggle switch.** V21 has `PressedStateTags` on `HmiButton` only, and reading it from `HmiToggleSwitch` throws "not
  supported", which the screen backup takes as a property it cannot keep (`Test44`). **`DrawUnifiedScreen` refuses a screen with a
  toggle switch on V21.**
- **1, the PLCSIM connection** (`Test11.DescribeSimulationConnection`): the device is found at 192.168.0.1 and the connection is not
  made. Not diagnosed; it may follow from simulation support.

The run's report: `openness-v21-first.trx`, in the session's scratch folder, not kept.

**Since, the same day.** The suite's working folders take eight characters of a GUID instead of thirty-two, and `TestProject1.zap21`
was made again with its eight PLCs compiled (0 errors) and its restorable data kept: **second run 601 passed, 12 failed**, the 20
failures of the suite's own making gone. Then, each run against TIA Portal by its own test classes:

- `EnableSimulationSupport` reads and writes `PlcSimulationSettingsProvider`, a service of the project, on V21 (`TIA_V21`); V20 keeps
  the attribute. Measured: the setting no longer throws.
- `UnifiedScreenReader` skips a property TIA Portal answers "not supported" for on that item, as there is nothing to keep:
  `Test44` 3/3.
- `CreateLibraryTypeVersionFromDocument` on V21 starts the next version through the instance (`LibraryTypeVersion.Edit(
  LibraryTypeInstanceInfo)`) and then replaces what it holds with the document (`CreateOptions.Override`), taking the version back
  on a failure. Passing the instance's group to the new `CreateFromDocuments` overload was tried first and refused the same way.
  `Test61` 14/14.
- The download connection tries the target interface and then the subnet address, and says for each whether it applied and
  configured. On V21 both **applied and did not configure**; downloading anyway answered "Connect to module PLC_0 failed", so
  `IsConfigured` still tells the truth and the check stays. The connection API is the same on V20 and V21, member for member.
  **The likely cause is the machine:** the PLCSIM virtual adapter `Ethernet 2` holds `169.254.17.238/16`, not the
  `192.168.0.100/24` it was given on 2026-08-13, while the controller is at 192.168.0.1; the device scan works at layer 2 either
  way. Setting that address needs an administrator, so it is the user's to do. `Test11` and `Test20`, 5 tests, wait on it.

**The address was it.** The user set `Ethernet 2` to 192.168.0.100 (mask 255.255.0.0, which still holds 192.168.0.1): the cell's
three downloads to PLCSIM went through and ran. The one `Test11` download that still failed after them passed alone, and the whole
`Test11` class passed alone twice; in the suite's own order it did not fail.

**Third full run, V21 (2026-11-11, 46 min): 613 passed, 0 failed, 4 skipped** — the three multiuser-session tests and the one
skipped before.

Code review 2026-11-11, third round (`/code-review high`), ten findings. Fixed, and the affected classes run again against TIA Portal
(`Test11`, `Test16`, `Test20`, `Test55`, `Test58`, `Test62`, `Test63`, `Test64`: 121/121): a connection candidate that throws no
longer stops the next one from being tried; an empty temporary folder left behind no longer turns a written archive into a failure;
an upgrade whose result is refused says the copy it left is on disk; simulation settings are asked of a local session too instead
of refusing it (whether a session offers the service is unmeasured); the archive tool's text no longer says TIA Portal adds the
extension. Left, each with its reason: the library backup's archive name, marked unmeasured in `GlobalLibraryAccess` (a V21
project archive gets no extension, a library archive may not either); `.ap15_1`-style names and sessions outside the version rule;
a leftover `.backup` folder and a project at a drive root; the suite's fixtures being V21 only, as its `README.md` says; no
`CancellationToken`, as an Openness call cannot be cancelled once made.

**Tests:** Governance 1010, Spec 133, OpcUa 33. Build: 0 warnings.

**Next, in order (done the same day, see above: the pull request, PR #68, and the library archive's extension):** the user's commits and pull request; then whether a V21 library archive gets an extension; then measuring again
what else was measured on V20; then the HMI connection template below, merged unfinished in PR #67, whose
`HmiTemplateProject.zap20` needs the same upgrade.

### HMI connection template, unfinished — 2026-11-09, merged unfinished as PR #67

**Not ready for use.** Pushed as it stood because the user was replacing TIA Portal V20 with V21 on this machine, and merged so;
the remaining work and its measurements happen on V21.

Two new tools. `CreateDeviceGroupTemplate` makes a device group of the open project, with the integrated HMI connection made
by hand in it, a master copy in a global library. `CreateDevicesFromTemplate` places one, joins the first Ethernet interface of
each device to a subnet, protects each PLC with a stored secret by name, and compiles each device.

Measured on TIA Portal V20, 2026-11-08: a placed copy keeps its connection. Placing it again renames everything without a word
(`Group_2`, `PLC_2`, `HMI_RT_2`) and repeats its addresses. A PLC refuses a weak password, and a second one. Without a password it
does not compile. **Tests, on V20:** `Test62DeviceTemplates` 9/9; `Test16GuardedWrites` passed its entries. Governance 986/988
(2 skipped, as before). Builds with 0 warnings for V20 and for V21. No test has run on V21.

Security review: the value does not leak (traced from `Reveal` to `Protect`). **To fix before merging:**

- `CreateDevicesFromTemplate` proposes on `ChangeTarget.Program(templateName)`, a label that gates nothing. Propose on what it
  writes (the project, the library through `GlobalLibraryFile`) with `TargetToPropose`, and put the secret's name in the plan.
  "Nothing existing changes" in its description is false when the subnet exists.
- In `PortalDeviceTemplates`: find the subnet before `CreateFrom` or inside the undo; keep the topology first when joining an
  existing subnet; do not drop a device with no Ethernet node without a word; walk `placed.Groups`; use `UnifiedRollback.Undo`; connect
  through `SubnetConfigurator.Connect`; ignore empty addresses in `CheckAddressesFree`; report devices renamed as well as the
  group; list PLCs that already had a password.

**Next, on V21:** building for V21, V21 test assets and a first run of the Openness suite there are done (2026-11-11, above). Left:
remake `HmiTemplateProject.zap20` for V21, run `Test62DeviceTemplates` there, and the fixes listed above.

### A local secret store, encrypted with Windows DPAPI — 2026-11-08, branch `work/local-secrets`

From `main` after PR #65. What the next branch, the HMI connection template, needs: a PLC's protection password that never
goes through the conversation. So **no MCP tool takes or returns a value**. A person stores one in their own terminal:

```powershell
TiaMcpServer secret set NAME [--replace]
TiaMcpServer secret list
TiaMcpServer secret delete NAME
```

The value is typed twice, hidden, and refused if piped or given on the command line, where the shell's history would keep it.
`ListSecrets` gives a model the names only. `DpapiSecretStore` keeps one file per secret under the account's local data,
encrypted with DPAPI `CurrentUser` and bound to its name, so a renamed file does not read as another secret. The folder is
deliberately not an option. No message repeats a name, as a value typed in the wrong place must not come back on the screen.

Security review 2026-11-08 (`/security-review`): no finding at or above its confidence bar. Its known limit is DPAPI's own:
any process of the same Windows account can decrypt. **`Reveal` has no caller yet**; where the template calls it needs its own
security review, as the value must not enter `Exception.Data`, a plan, the audit trail or a response.

Code review 2026-11-08 (`/code-review high`), ten findings. Fixed: disk and DPAPI failures fell out of the command as a stack
trace; names were repeated on screen; an account with no local data folder made the path relative to the working folder; a failed
write left a temporary copy, which `delete` would not reach; the value was asked for before the name was checked; a pasted value
could overflow the reader; `ListSecrets` skipped the error model; the store was built in three places. Kept: a fixed folder, on
purpose, and `Reveal`, which the next branch calls.

**Tests:** Governance, TIA Portal not needed. The real executable was run for `list` and for its refusals of a piped value and of a
value on the command line. Build: 0 warnings. **Not exercised:** the hidden typing itself, which needs a person at a terminal.

**Next:** the pull request, which the user opens and merges; then the device group template, measured 2026-11-08, with
`assets/HmiTemplateProject.zap20` from the probe copy of the class project, as the user agreed.

### Library types of blocks and PLC data types from documents — 2026-11-08, branch `work/library-types-from-documents`

From `main` after PR #64. Two new tools:

- `CreateLibraryTypeFromDocument`: a project library type from a SIMATIC SD document declaring a function, a function
  block or a PLC data type, with its first version in work and a linked instance in the program.
- `CreateLibraryTypeVersionFromDocument`: the next version in work of such a type from a document named after it, or,
  when asked, a replacement of what the version in work holds. It changes the program too, so the program's blocks and
  types, the type's versions and the instance as a document are kept first.

**Measured on TIA Portal V20 (2026-11-08, on copies, never saved).** `Types.CreateFromDocuments` wants the group of the
document's own kind as its target; the instance lands in that group. A name the program holds is refused. A new version
needs a released one and an instance, takes no target when the instance is in a subgroup, and moves the instance onto it
with the document's content; `Override` replaces what a version in work holds. **A document that does not compile is taken
without a word**, and only `Release` refuses it. `Discard` on a type's only version removes the type and its instance; on a
later one it puts the instance back on the version before, content included. `TransferResultState` has only `Success` and
`Warning`.

So each write compiles the instance afterwards, and what does not compile is refused and undone. Rules in
`LibraryTypeDocumentRules`, tested without TIA Portal. Both tools write to the program and to the library, so
`GuardedWrite.TargetToPropose` makes a policy allow both, and records a refusal against the target it refuses.

Review round 2026-11-08 (`/code-review high`), ten findings, all fixed: the policy never saw the library; a compile that threw
undid nothing; the undo of `replaceInWork` could restore another version's content when the instance was not on the version in
work; undo failures replaced the real error or hid an ended session; a missing created type or version went unnoticed; the tools
skipped `RequireDocumentSupport`; a document's header was misread on a quoted brace or a block comment, and a second declaration
passed. The message now asks to compile the program, as only the instance is compiled.

**Tests:** against TIA Portal V20, `Test61LibraryTypesFromDocuments` 14/14 and `Test16GuardedWrites` 69/69. Governance 931/933
(2 skipped, as before). Build: 0 warnings. **Not exercised:** a type with instances in two PLCs, including the refusal for an
instance not on the version in work; the failure paths inside each undo, as no test can make TIA Portal fail them.
**Not built:** a library folder for the new type (measured to work); master copies in a global library; deleting a type or version.

**Next:** the pull request, which the user opens and merges; then the device group template for the integrated connection,
measured 2026-11-08.

### WinCC Unified script modules — 2026-11-08, branch `work/unified-script-modules`

From `main` after PR #63. Two new tools, for the Scripts folder of a Unified HMI's project tree:

- `GetUnifiedScriptModules` (read): each global script module's name and its JavaScript as TIA Portal holds it.
- `WriteUnifiedScriptModule`: creates a module, or replaces one when `replace` is true. Every module of the HMI is
  exported first, and each export is confirmed on disk.

**Measured on TIA Portal V20 (2026-11-08, on copies, never saved).** Openness V20 holds a module's code in no property:
it comes and goes as `NAME.hmi.yml` and `NAME.hmi.js`, and `Import` refuses a folder without the YAML. A module of a name
already there is replaced without a word. JavaScript that does not parse is imported and compiles with no error.
`HmiScriptModule` has **no `Delete`** (reflection), so a module made through Openness can only be replaced or deleted by hand.
TIA Portal does not store a module as written, it rebuilds it: every top-level function comes back with `export`, in its
order, and anything else (imports, variables, classes, comments) moves to the module's global definition area, in its order,
above a generated comment. A function closing on its own line is moved to a line of its own.
**`export default` is corrupted** (`default function () {`, which does not parse), and an export list stays beside the
`export` put on the function, exporting it twice; both are refused.

Syntax is checked by TIA Portal itself: `SyntaxCheck` exists only on an event handler's script, so a throw-away screen holds
one for the moment of the check, with the code as its body, imports and `export` blanked so the reported lines stay the
caller's. A test proves the refusal comes from there, with code whose brackets balance and which our own
`UnifiedScriptChecker` passes. Faults of the kind `CheckUnifiedScripts` finds refuse the write too; its warnings come back
as findings.

The read-back compares by what TIA Portal does on import: the same functions in the same order and the same other
statements in the same order, token for token, comments aside. Rules in `UnifiedScriptModuleRules`, read with
`UnifiedScriptLexer`, whose tokens now carry their offsets, never with a regular expression over the code.

Review round 2026-11-08 (`/code-review high`), ten findings, all fixed: a failed read-back left the import in place (a replace
is now imported back from the backup; a new module cannot be removed, and the failure says so); the write skipped
`AsHmiWriteFailure`, so an ended session was not forgotten; the export refusal and the syntax body used line-anchored
regular expressions, missing an export later on a line and refusing text that was none; a missing backup file went unnoticed;
the read-back sorted its tokens and passed `b - a` for `a - b`; the plan and audit said nothing of the code (now its length
and SHA-256); a name could end in a newline or be a word YAML or Windows reserves; a syntax check with no answer passed; the
import pattern could go quadratic.

**Tests:** against TIA Portal V20, `Test60UnifiedScriptModules` 14/14 and `Test16GuardedWrites` 67/67. Governance 901/903
(2 skipped, as before). Build: 0 warnings. **Not exercised:** no test can make TIA Portal keep something else, so the undo
after a failed read-back is read, not run. **Not measured:** calling a module's function from a screen at runtime.
**Not built:** deleting a module (no API).

**Next:** the pull request, which the user opens and merges; then block and PLC data type library types and versions from
documents, and the device group template for the integrated connection, both measured 2026-11-08.

### Master copies — 2026-11-07, branch `work/master-copies`

From `main` after PR #62. Four new tools:

- `GetMasterCopies` (read): the master copies of the project library or of a global library file (read-only),
  with every folder by path and each master copy's name, path, author, creation date and contents. Each content
  item gives its name, its Openness type and its kind: `block`, `tagTable` or `plcType`, or null for anything else.
- `CreateMasterCopyFolder`: a folder in the project library; the folders above it must exist.
- `CreateMasterCopy`: a master copy of a block, a tag table or a PLC data type, by kind and exact path; nothing in
  the program changes. A folder already holding a master copy of that name is refused.
- `CreateFromMasterCopy`: a block, tag table or PLC data type in a program from a master copy. What it is created
  as is read from the master copy's content description, which must hold exactly one of the three. An object of
  that name anywhere in the program is refused first (a block against blocks and data types alike, as they share
  names), and `MasterCopyMode.ThrowIfExists` is asked for besides, as the default mode renames without a word
  (`Main_1`, measured 2026-11-01). The program's blocks, types and tag tables are exported first.

Rules in `TiaMcpServer.Portable/Library/MasterCopyRules.cs`, tested without TIA Portal (`MasterCopyRulesTests`).
The writes go through `GuardedTool.Run`: the two library writes target `library` and keep a listing of the master
copies before; `CreateFromMasterCopy` targets the program and group, and exports the program first, as `ImportBlock`
does, with its tag tables besides. All three are in `Test16GuardedWrites`.

Review round 2026-11-07 (`/code-review high`), ten findings. Fixed: a block named like a data type passed the name
check; a tag table's path was refused as a pattern for holding a dot or a bracket; a folder spelled in another case
was echoed back in the caller's spelling; `CreateFromMasterCopy` kept no backup; the reader walked the folder tree
and read the contents twice; `TagTableLocator.Find` and the new `FindGroup` walked groups twice over. Measured,
then fixed: **a tag table's own tags are not named in its content description, and TIA Portal renames one the
program already holds without a word**, even with `ThrowIfExists` (`MC_Running` became `MC_Running(1)`, 2026-11-08).
The first version of the test looked for `_1`, the block spelling, and passed while the rename happened; printing what
was created showed it. `TagTableFromMasterCopy` now reads every tag and constant name before, checks the new table
for a name of the program's with a number in brackets after (`MasterCopyRules.RenamedOnCreate`), and deletes the
table again and refuses when it finds one.
Kept as the codebase has it: tag table groups are matched exactly, as every tag tool matches them, while block and
type groups ignore case; collaborators such as `TagTableReader` are created where used, as across `Portal`.

Read from `Siemens.Engineering.dll` by reflection on 2026-11-06, not yet run: the concrete OB, FB, FC and data
block classes are master copy sources and the `PlcBlock` they share is not, so the cast is checked; a watch table,
an alarm text list, classic HMI screens and tags, and hardware are sources too, and creating from them is open.

Also measured 2026-11-08: a device just added has a `Main` that never compiled, which TIA Portal V20 exports neither as
SimaticML nor as a document, so the backup every program write takes refuses the write until the program is compiled.

**Tests:** against TIA Portal V20, `Test59MasterCopies` 20/20 and `Test16GuardedWrites`: 86/86. Governance 852/854
(2 skipped, as before). Build: 0 warnings. **Not exercised:** no test can provoke a failed delete of the renamed
table, so that path is read, not run; a tag renamed by another spelling than a number in brackets would not be seen.
**Not built:** deleting a master copy, as Openness cannot export one to keep it first (a copy into a scratch global
library is the candidate); writing master copies to a global library; the other source kinds above.

**Next:** run the tests with the user's permission; then, at her request of 2026-11-07, a systematic search for
every way to make libraries, HMI and WinCC Unified work through the server.

### Library versions and a global library of one's own — 2026-11-01, branch `work/library-versions`

From `main` after PRs #60 and #61. Five new tools: `CreateGlobalLibrary`, `PublishLibraryTypes` (project
to global), `EditLibraryType` (a new version in work), `UpdateUnifiedFaceplates` (instances to another
released version) and `CreatePlcTypeFromLibrary`. New policy family: `global-library/<full folder>`, e.g.
`global-library/C:/Libraries/Faceplates`, as a global library is a file outside the project, often shared,
and a rule for one must not reach another of the same name.

Measured on V20 by a probe on a copy of the class project 0967_1, never saved:

- `UpdateProject` takes only `PlcSoftware` or `HmiTarget`, never a Unified HMI. Writing a container's
  `ContainedType` moves it instead, keeps what its interface was given, and the HMI compiled with no
  error. A version number that does not exist is refused.
- `Edit` on a faceplate gives the next version in work; a second one is refused ("Parallel editing is
  not supported"). `Discard` drops it. A version with instances cannot be deleted, one without can.
  A PLC data type refuses `Edit` without a test instance, so the tool refuses it first.
- Publishing a type only in work **copies nothing and says nothing**: refused first.
- `CreateFrom` on a program already holding the PLC data type answers with it and no error: refused first.
- A global library open read-write takes types and master copies. One already open is refused, as
  saving it would save what is pending there; it is archived to the backup before it changes.
- `Directory.CreateDirectory` returns a `DirectoryInfo` printing only the folder's name, which Openness
  refuses as "cannot be a relative path": found by `Test58`, as the probe had used `new DirectoryInfo`.

Measured and **not built**, for the next branch: master copies. A block and a tag table become one, and
a Unified screen cannot (it is no `IMasterCopySource`). `CreateFrom` with its default mode renames without
a word (`Main_1`, `Main_2`), so `ThrowIfExists` must be asked for. Also open: moving PLC instances to a new
version with `UpdateProject`, block types from a library, and classic WinCC faceplates.

First review round, 2026-11-02, ten findings, all fixed:

- `PublishLibraryTypes` archived to the registry's relative default root, which Openness refuses: made full.
  `Test58` then measured what the review could not: TIA Portal refuses an archive path over **143 characters**.
  An archive also refuses a target already there; the registry gives each write its own folder.
- A type already in the global library, named or depended on, is refused before anything is added, and what
  was named is read back before saving. So types sharing a data type are published together, in one call.
  **Not measured:** what publishing over a type a global library holds does; only the copy into a project
  library was measured to renumber. Publishing a new version of a type to its library waits for that.
- A failed close after a save is a warning beside the result, not a failure of what was done.
- A move's reading back is inside its undo, which puts back what each interface held; the message says moved,
  not placed, and the undo says changed, not created.
- The policy target is the library's full folder, not its file's stem.
- `CreatePlcTypeFromLibrary` looks in subgroups too, and `PublishLibraryTypes` reads only the types named.

Second review round, 2026-11-02, ten findings, all fixed:

- A library is archived to a short folder and the file moved, as a backup folder under the default root is already
  over the 143 characters on its own: every publish would have failed on a normal install.
- A move compares each interface before and after: a version dropping a property holding a value is refused and
  undone (`UnifiedFaceplateMoveRules`). What TIA Portal itself does in that case is **not measured**, as Openness
  cannot change a faceplate's interface to try it.
- `CreatePlcTypeFromLibrary` refuses a dependency the program holds too. Publishing checks what released versions
  depend on, not a version in work, and reads back all it brought; a type it never touches cannot stop it, as the
  library is described only after the save.
- A device path (`\\?\`, `\\.\`) and an administrative share (`\\host\C$`) are refused as targets. A junction, an 8.3 name
  or an ordinary share of a local folder is not resolved: write the allow list narrowly, not a deny rule against those.
- `C:Libs` is no full path; a move's failure is a write failure, not a bad request; a failed undo names the screen.

Tests: build 0 warnings; Governance 832/834 (2 skipped, as before); against TIA Portal V20, `Test58` (20), `Test54`,
`Test55` and `Test16`: 98/98. **Not exercised:** no tool makes a PLC type group, so `Test58` cannot reach the subgroup
walk; a test cannot provoke a failed close, a refused or lossy move, or a failed undo, so those paths are read, not run.

**Next:** the pull request, which the user opens and merges; master copies. **Later, at the user's request on
2026-11-03: several template libraries, made together**, not one now from the class practice alone. Each is a global
library drawn by hand once, with one tool building a cell from it and a behaviour check over PLCSIM, and the class
activity 0967 from nothing as the proof; that still needs the HMI connection made by hand. Whether a class project
may enter the repository as a template is the user's to decide. The practice's traps, measured 2026-11-02 by
driving the TIA Portal window: a fill `Transparent` takes no click at runtime; `InvertBitInTag` with bit 0 toggles
a Bool; style `Extended` greys pastel colours and `Bright` keeps them flat, and changing it needs a full download;
a popup's script names `"PANELL CONTROL_V_0_0_6"`, type name with its space, and Openness cannot read that script.

### Log settings and trend controls — 2026-10-30, branch `work/unified-log-settings`

Stacked on `work/unified-faceplates`. Four new tools: `SetUnifiedLogSettings`, `GetUnifiedTrends`,
`SetUnifiedTrends`, and `GetUnifiedLogging` now gives each log's settings.

**Log settings.** Size, period, segments and backup of existing data logs and alarm logs; only what is
given changes. Measured on V20 (probes on new projects, nothing saved): a new log holds 1000 and 7
days, segments 100 and 1 day, no backup; hours above 23, minutes or seconds above 59 are refused; up
to 100000 days were taken and 2147483647 refused, so 99999 is the most asked for. **Every single
write that leaves a segment larger or longer than its log is refused**, even when the writes after
it would end valid, so `UnifiedLogSettingsPlan` orders them: the log is widened past both segments
(size, and days plus one), the segment written, then the log narrowed, seconds first and days last.
A log growing from 1d 3h 59m to 1d 4h would otherwise pass 1d 3h 0m; found reviewing the plan, and
its test fails with the fix removed. The plan is checked against a fake log that refuses what TIA
Portal refuses, over 500 seeded random changes. **The backup path is read-only while the backup is
off**, found by `Test56` against TIA Portal: the backup is switched on before its path is written,
and the switch and the path are kept apart, as TIA Portal keeps a path while off. `StorageFolder` is
read-only, so storage stays `Default`. All or nothing: each log touched is put back by the same plan.

**Trend controls.** `SetUnifiedTrends` fills a trend control that shows no trend yet, as
`DrawUnifiedScreen` draws one (`trendControl`): trends in the first area, each a tag's live values
(`Level`) or a logging tag's (`Level:Level_log`), with legend name, colour and mode, and the time
axis range. Measured: a new control has one area with one empty trend, a bottom time axis of 1
minute; `Tag:LoggingTag` with an unknown tag is refused by Openness, a bare unknown name was taken,
so both are checked first; the range factor runs 1 to 32767; trends are deleted with `Delete`, which
the undo uses. A control already showing a trend is refused rather than overwritten.

`/code-review high` on log settings, one round, ten findings, all fixed: the backup folded into one
string lost a path stored while off and missed a backup on with no path (now a switch and a path,
`DescribeExactly` in the backup); the unmeasured day limit (measured, above); `CreateUnifiedLogging`'s
read back paying for every log's settings (`isFullRead`); a segment of no time; the start parsed
loosely (now `yyyy-MM-ddTHH:mm:ss`, no zone); a backup path of spaces turning the backup off; an empty
request reported as a change; a restore swallowing its reason (`TryRestore`); these docs.

Tests: build 0 warnings; Governance 802/804 (2 skipped, as before). Against TIA Portal V20 on this
branch, `Test53`, `Test56` (6), `Test57` (4) and `Test16` (with 2 new refusals): 78/78; and earlier
the same day `Test54`, `Test55` and `Test16` of the faceplate branch after its second review round,
all passing.

`/code-review high` on the trend code, 2026-11-01, one round, ten findings, all fixed. The serious one:
`DrawUnifiedScreen` would have deleted a control's trends without a word, as a list of parts is not a
property the coverage check sees and the backup keeps none of it; `UnifiedBackupCheck` now refuses,
and its test fails with the rule removed. The same blind spot remains for other lists of parts
(function trend areas, alarm control columns), set by hand. The rest: the undo put back only the
first trend; a `timeRange` dropped when no bottom axis takes it; names in the first language rather
than the editing one; colours losing their alpha; the "already shows" check on the first area only
and after reading every tag (now every area, first, and only the tags named).

`Test57` provoking a real refusal found what no probe had: **a trend's source cannot be emptied**,
`""` and null both being refused ("Empty string is an invalid PropertyValue"). A trend deleted and
created anew has an empty source and the same defaults, so that is the undo.

Tests after the review: Governance 803/805; against TIA Portal V20, `Test57` 6/6 with the final
undo, `Test44` and `Test16` passing (74 of 75, the other being that undo, before its fix).

**Next:** the user's commit of these fixes, on PR #61; then `Edit` (a new version in work) and
updating instances to a new version.

### Faceplates and library types — 2026-10-30, branch `work/unified-faceplates`

Stacked on `work/unified-logging` (PR #59), itself on `work/a4-close` (PR #58). Asked for by the
user to do the class activity 0967 "HMI UNIFIED 1" (flour mill motors: a UDT, an FB, a monitoring
faceplate and a control faceplate) from nothing through the MCP.

**What Openness V20 cannot do, measured:** create or draw a WinCC Unified faceplate type. In the
library it is a plain `LibraryType`: no export format (`GetSupportedExportFormats` is empty),
`CreateFromDocuments` answers "required products are missing", and nothing of its content is
reachable; reflection over `PublicAPI\V20\Siemens.Engineering.dll` finds no Unified faceplate type
class at all. So a faceplate is drawn once by hand in TIA Portal and kept in a global library;
everything after that is the MCP's. The integrated HMI connection (H10) is likewise made by hand.

**Five new tools.** `GetLibraryTypes` (project library, or a global library file opened
read-only), `CopyLibraryTypes` (global → project, with the types each depends on),
`ReleaseLibraryType` (the one version in work), `GetUnifiedFaceplates` and `PlaceUnifiedFaceplates`
(instances on an existing screen, interface given tags as `{"tag": "M1"}` or texts, all or
nothing). New policy targets: `library` for copies, `library/<type>` for releases.

Measured on V20 by probes outside the repository, on copies of the class project 0967_1 (its two
faceplate types were left in work), never saved:

- An instance is `ScreenItems.Create<HmiFaceplateContainer>(name, "V0.0.1\TYPE")`; the type name
  alone, `V 0.0.1\...` and a version in work are refused. It comes at the type's own size.
- An interface property is given its value as a string: a tag's name, or plain text that TIA
  Portal wraps as a `ProjectText` document. A tag dynamization is "not supported". Any name is
  taken; only the compile says "does not exist", also for a tag of the wrong type. The property
  does not expose its type, so the tool checks that tags exist, and the compile checks the rest.
- `Release` takes a repeated number and keeps two versions under it (two `0.0.1`): refused first.
- Copying a type the project library already holds renumbers its version in work (`0.0.1` in work
  became `0.0.2` in work) without a word: refused. The UDT a faceplate depends on comes with it.
- A global library opened read-only is enough to copy from; `GlobalLibraries.Create` is generic.
- `DrawUnifiedScreen` already refuses to redraw a screen holding a faceplate, as its backup cannot
  draw one back: draw the screen first, place the faceplates last.

Measured on the same day by another session, on the user's own project (memory
`udt-tipo-libreria-openness`): `Release` with `AutomaticallyCreateOrReleaseDependenciesIfRequired`
gave the FB using a released UDT a new version in work. So `ReleaseLibraryType` uses
`DoNotAutomaticallyCreateOrReleaseDependencies`, and refuses a type whose dependencies are still in
work: a faceplate whose UDT is released was released alike in both modes (probe, two copies). Not
reproduced here: the dependent case, as `Edit` on a PLC data type needs a test instance.

`/code-review high`, two rounds (governance is touched), ten findings each, all fixed. First:
a dependency the project already held was merged silently (the copy now checks every type it
would bring, transitively); two definitions of "in work" (one exhaustive switch now, an unknown
state refused); the copy's undo deleted in walk order and left folders (now passes until nothing
more goes, see `RepeatedRemoval`, then empty new folders deepest first); no backup on copy or
release (both write the library before); case handled three ways (aside everywhere, written as
TIA Portal spells it); a dead branch; repeated walks; `Close` masking the real failure; the
`GetUnifiedFaceplates` description claiming the input's shape; the `library` prefix claiming more
than it keeps apart (a device literally named `library` shares it, as with `simulation/`).
Second: a close failing after a successful copy reported the copy as failed (now a `warning`
beside the result); versions compared by `System.Version` equality, which counts parts (all in
three parts now); the dependency rule and the undo order untested (both portable and tested now);
an interface property given twice silently overwritten (refused); a failed copy classed as bad
input (now `WriteFailed`); `ReleaseLibraryType` not trimming the name before the policy; a second
copy of the screen-group walk; the "already open" path compared verbatim (now normalised, folder or
file); the project library walked four times on a copy (once).

Tests: build 0 warnings; Governance 769/771 (2 skipped, as before), 44 new; the release-number,
already-in-project and pass-order rules each caught by its test when removed. Against TIA Portal
V20, `Test54` (8), `Test55` (7) and `Test16` (with 3 new refusals): 71/71 after the first round.
**Not yet run against TIA Portal after the second round**: the user had TIA Portal open on her own
project, and the suite refuses to start beside another session. Run `Test54|Test55|Test16` first.
New assets: `FaceplateProject.zap20` (4.0 MB, the class project 0967_1 archived without
restorable data) and `FaceplateLibrary.zip` (2.7 MB, a global library made from it).

**Next:** the TIA run above; the user's commits; then log settings and the trend control; then an
`Edit` (new version in work) and an update of instances to a new version, measured on the class
project.

Log settings and the trend control were measured too, for the next branch: defaults 1000 MB and
7 days per log, segments 100 MB and 1 day; a segment larger than its log, more than 24 h, 60 min
or 60 s are refused on write; only `Default` and `Local` storage on a PC, and `StorageFolder` is
read-only, so `Local` cannot be completed; an empty backup path and an alarm log with no class
are refused only by the compile. A trend's source is `Tag:LoggingTag`, and nothing checks it.

### The Openness suite, two review rounds, and WriteScl with a TYPE — 2026-10-29, branch `work/unified-logging`

The full Openness suite on V20, with TIA Portal closed, on the branch as committed: 482 passed, 4
skipped, 1 failed. The failure was not logging: `Test36ProgramBackup.WriteScl_ATypeNotYetCompiled_BacksItUpAsSource`
(PR #57) failed on its *first* write. `SclBlockGenerator` counted only `PlcBlock`, so an SCL source
declaring only a `TYPE` was refused as "most likely invalid" after TIA Portal had already created the
type. The test had never run against TIA Portal before today. Now `WriteScl` returns `SclGeneration`,
blocks and PLC data types apart, and the tool answers `GeneratedBlocks` and `GeneratedTypes`: a type
name passed to a block tool is not found, so mixing them would mislead. Refused only when neither was
generated. Still open, and older than this: a source whose blocks generate in part is reported by what
was generated, with no word on what was not.

`/code-review high` over `work/a4-close` and `work/unified-logging` against `main`: ten findings. Fixed:
creating a data log a logging tag still names after the log was deleted would log it there silently
(now refused, like the classes); `GetUnifiedLogging` left out `CycleFactor`, so T1s x5 read as every
second (now read, and `CreateUnifiedLogging` takes an optional `cycleFactor`, a whole number from 1;
measured: 5 is taken and reads back); `undefined` as a mode is read as it is and the description says
`CreateUnifiedLogging` does not take it; the fixes of the first round had no tests; the writer held
state only `Check` set; the shared-name rule was checked only against TIA Portal; repeated Openness
lookups; the cost of reading every tag's logging tags was unstated; a remark said no backup was taken.
Not done: `ParseDocument`, `ReadEach` and `RequireUnique` are copied in six readers already on `main`,
and unifying two of them would leave the job half done. That is a refactor of its own.

The rules are now `UnifiedLoggingRules` in `TiaMcpServer.Portable`, over a `UnifiedLoggingState` of
names and links only, read by `UnifiedLoggingSnapshot`; `UnifiedLoggingChecker` is gone. So every
logging rule is tested without TIA Portal (`UnifiedLoggingRulesTests`, 11), the stray logging tag
rule checked by removing it and watching its test fail. A second round over the fixes: ten findings;
fixed the types reported as blocks, the state reusing the creation DTOs with an invented mode, the
shared-name rule missing from the rules, two linear scans; documented the full tag read when a data
log is created and that an HMI tag is found as TIA Portal spells it (as before this branch); left the
few extra `Find` calls.

Tests after both rounds: build 0 warnings; Governance 721/723 (2 skipped), Spec 133/133, OpcUa 33/33;
against TIA Portal V20, `Test53`, `Test36`, `Test9`, `Test16`, `Test17`, `Test19`, `Test31` and
`Test39`: 103/103, with the new `Test53` cycle factor and class-emptied tests and `Test9` type test.

**Next:** the user's commits; then the PRs, `work/a4-close` first; log settings and a trend control.

### Unified logging — 2026-10-28, branch `work/unified-logging`

`CreateUnifiedLogging` and `GetUnifiedLogging` (two new tools): data logs, alarm logs with the alarm
classes logged to them, and logging tags that log an HMI tag into a data log on change, cyclically
(with a cycle) or on demand. All or nothing, like `CreateUnifiedAlarms`, and read back in the shape it
takes. HMI-COVERAGE row R3.

Measured on V20 by four probes on copies of `UnifiedProject` in the server's own headless TIA Portal
(the user's window untouched, nothing saved). A logging tag names its data log, and an alarm class
its alarm log, **by string**: Openness refuses a name that is not a log. Data logs and alarm logs share
one set of names, unique in any case; a logging tag's name is unique among the logging tags of its HMI
tag only. With one data log a new logging tag is given it; with two it is left empty. Openness takes,
and only the compile refuses: a logging tag with no data log, a cyclic one with no cycle, an alarm log
no class is logged to. Each is refused by the tool first. Deleting a data log or an alarm log that is
still named succeeds and leaves the name pointing at nothing, so the undo deletes logging tags and
empties classes before it deletes logs, and the tool never deletes a log. An alarm class's log is set
back to empty with `''` (null is refused), which is why the tool only sets a class's log from empty
and refuses one already logged elsewhere: undoing it is then exact. Cycles T500ms, T1s, T2s, T5s and
T10s are taken; T100ms and T250ms are refused on an internal tag ("LoggingCycleConsistency check
failed") and named minutes or hours do not exist. Scheduled tasks (row E8) are not exposed by
Openness V20 at all.

The create-and-undo step the alarm writer had is now shared (`UnifiedRollback.Create`) rather than
copied, and an undo that cannot finish asks to undo the rest by hand rather than to delete it.

`/code-review high`: ten findings, all fixed — an alarm class's log changed with no saved previous
state (now `alarm-class-logs.json` in the backup registry, before any class changes); a class still
naming a deleted log would have been logged to a new log of that name without the plan saying so (now
refused, asking to empty its log); a missing tag, log or class came back as invalid state rather than
invalid parameters; an existing logging tag was found by exact name only; a cycle read back on a logging
tag that is not cyclic would not go back in; a refused class was reported as its log; a class twice in
one log was reported as one in two logs; reading back read every tag's logging tags; the shared
create step took five parameters; an undo that could not empty a class said to delete it.

Tests: Governance 702/704 (2 skipped; `UnifiedLoggingListReaderTests` 12, `UnifiedLoggingSummaryTests`
1). For tonight, against TIA Portal: `Test53UnifiedLogging` (read back, compile with only the known
messages, four refusals, a class already logged, a refused cycle undone, the classes' logs saved first) and `Test16` with the new
refusal; `Test51` again, for the shared undo step.

**Next:** the user's commit; tonight the Openness suite; then log settings (size, duration, storage)
and a trend control on a screen to show a data log.

### A4 closed: a killed server's TIA Portal is left running, on purpose — 2026-10-28, branch `work/a4-close`

The last open part of A4 was a TIA Portal the server starts itself and leaves running with no
window when the server is killed. A fix was written and not kept: a Windows job object with "kill
on job close", so that the operating system ends that TIA Portal when the server's process ends.
`/code-review high` found what decided against it, and the user chose to drop it:

- A server killed in the middle of a save or an import would have TIA Portal killed in the middle
  of the write: unsaved work lost, and the `.ap20` possibly left locked or damaged. Left running,
  that TIA Portal keeps the work, and the next `Connect` attaches to it, since it holds the project
  (PR #55). A leftover process is recoverable; a broken project is not.
- A TIA Portal started with a window would have been bound too, and killed with the user working
  in it. The rest followed from the same design: helper processes TIA Portal starts outside the
  job, a release blocking up to 60 s without a cancellation token, a failed bind swallowed.

So the leftover stays, and it is the cheaper failure. What the user does with one: `Connect` to
it, save, and `Disconnect`; or close it in Task Manager when nothing in it matters.

**Next:** the user's commit; tonight the Openness suite; then WinCC Unified logging (row R3: data
logs, alarm logs and logging tags, all exposed by Openness V20 as `HmiDataLog`, `HmiAlarmLog` and
`HmiLoggingTag`; scheduled tasks, row E8, are not exposed at all).

### TIA Portal V21 build — 2026-10-28, branch `work/v21`

The server builds for V20 (default) or V21 with `dotnet build -p:TiaVersion=21`; any other value
fails the build. One binary cannot serve both: V21 split `Siemens.Engineering.dll` into modules
(`Siemens.Engineering.Base`, `.Step7`, `.WinCC`, `.WinCCUnified`, ...), Siemens states that an
application built against an earlier version is not compatible with V21, and the Openness resolver
2.x is V21-only while 1.x is pre-V21-only. So the V21 build references resolver 2.0 and the V21
Openness package, defines `TIA_V21`, and `Openness.BuiltForTiaMajorVersion` is 21. A V21 build asked
to drive an earlier TIA Portal refuses at start with the reason, on stderr, instead of failing on the
first Openness type with a missing assembly that names no version. On a machine without V21,
`SiemensEngineeringDirectory` or `OPENNESS_V21_PATH` points at a copy of `PublicAPI\V21\net48`.

`New-Release.ps1 -TiaVersion 21` packs a separate artefact named with a `-v21` suffix, building with
`--no-incremental` since both versions build into the same folder and a leftover of the other would
ship a binary bound to the wrong API. `Test-Preconditions.ps1 -TiaVersion 21` looks for
`PublicAPI\V21\net48\Siemens.Engineering.Base.dll` under `Portal V21`.

Run by the user on TIA Portal V21 in a virtual machine on 2026-10-27, with her HMI changes, and
reported as working well. What ran there, as she reported it on 2026-10-29: generating an HMI screen,
which came out well laid out and with its components animated. No test class ran on V21, so the V21
column of the HMI rows marked "to confirm on V21" stays open except for screen generation. The V20
build is unchanged and compiles without warnings.

**Next:** the Openness suite on V21; the other HMI rows on V21.

### Working with the user's TIA Portal open (A4) — 2026-10-27, branch `work/tia-open`

`Connect` no longer attaches to whichever process Openness lists first. It takes, in order, the
process holding the project the caller names (new optional `projectPath`), one with a window, and only
then a headless one, preferring one with a project; it says which and why (`processId`,
`hasUserInterface`, `ownsProcess`, `reason`). A requested project open nowhere leaves no project
current and says so, rather than taking whichever the portal holds. The choice is
`PortalProcessSelector` in `TiaMcpServer.Portable`, tested without TIA Portal.

**A project in a TIA Portal the server did not start is never closed by it.** Before, the `OpenProject`
tool began by closing whatever was open (in the user's window, her project, unsaved changes
included), and `CreateProject`, `RetrieveProject` and opening a `.als` session did the same. Now
`ProjectOpeningRule` decides: a project already open is used where it is; one held by another TIA
Portal makes the server move to that one (it is locked there, the 2026-10-15 failure); the server's
own TIA Portal may have its project replaced; anyone else's refuses with the reason. Projects are
compared by full path, not by name, so two `Tolva` projects in two folders are no longer one.
`GetState` no longer picks a project either; it only lets go of one the user closed by hand. A second
`Connect` detaches from a portal it attached to, and keeps one the server started (reason
`KeptOwnPortal`): releasing that one would close its project unsaved.

**Measured on V20: `TiaPortalProcess.Dispose()` closes that TIA Portal.** A window listed by
`GetProcesses()` and left alone was alive fifteen seconds later; listed and disposed, it was gone.
The first version of this branch disposed the processes it did not choose and closed the user's
window twice during the measurement. No process descriptor is disposed now, against CLAUDE.md's
"dispose every TIA object", and the code says why. Detaching (`TiaPortal.Dispose()` on an attached
portal) leaves the window running, measured across five server sessions. Also measured: TIA Portal
refuses a project path over 143 characters, and each rebuilt server executable triggers Openness's
permission prompt in the user's window again: twice, the first `Connect` of a rebuilt executable
failed with "Security error ... The operation has timed out" after six to eight minutes, and the next
one, seconds later, attached. The extra `Siemens.Automation.Portal.exe` that appears beside a
window with a project open is its own `SearchReplaceBackgroundProcess`, a child, not a leftover.

Measured through the MCP over stdio against a TIA Portal V20 window opened by hand, on a retrieved
copy of `TestProject1`: attached to the window with a headless leftover running beside it; attached
by `projectPath` to the holder; a read, a guarded `CreateTagTable` and a compile 0/0 in that window;
opening another project refused with the window's project still open; the same project reused;
`CreateProject` refused; a malformed `projectPath` a validation error that keeps the connection; no
process left behind after any session.

`/code-review high`: ten findings, all fixed — a second `Connect` leaked an owned portal; `CreateProject`
and `RetrieveProject` still closed the user's project; opening a session still closed hers; a
requested project open nowhere silently became the window's project; the refusal said a project the
server opened was "not the server's"; switching to the holder let go of the current portal before
finding it; a malformed path was an operation failure; `GetState` read the name of a project the user
had closed; a session open beside the requested project stood in for it; `OpenProject` was over
the method limit and listed every process even when the project was open where it was. Measuring the
fixes found one more: `GetState` re-picked a project right after `Connect` said none was current.
A second round, since this guards the user's work: ten findings, all fixed — that second `Connect` now
closed an owned portal's project unsaved (now kept); a session still opened beside a project in the
user's window (now `ProjectOpeningRule` decides for sessions too, and `OpenSession` has the single
decoration point instead of `catch (Exception) { return false; }`); session names stood in for paths
within the user's portal (now anything open there refuses); `SaveAsProject` left the remembered path
behind, so `GetState` would have let go of the project; the "not open" warning was judged by the reason
a process was chosen rather than by the project made current; moving to the holder released the
current portal before attaching to the holder; one process that could not describe itself failed the
whole `Connect`; a `TiaPortal.Dispose()` that threw left the server holding a dead portal.

Tests: Governance 651/653 (2 skipped), `PortalProcessSelectorTests`, `ProjectOpeningRuleTests` and
`ProjectFilePathTests` new, the refusal test failing when the rule is removed. Not run yet: the
Openness suite (it refuses to start while a TIA Portal is open), and no test of it covers A4 yet.
Not measured: moving to a holder (`AttachToHolder`), a project closed by hand before `GetState`, a
second `Connect` keeping the server's own portal, and `SaveAsProject` keeping the project current.
Still open in A4: a TIA Portal the server started is left running when the server is killed rather
than stopped.

**Next:** the user's commit; then the Openness suite with TIA Portal closed, and the leftover after a
killed server.

### Unified script checker — 2026-10-25, branch `work/unified-alarms`

`CheckUnifiedScripts` (one new tool, read only): the scripts of a WinCC Unified screen, or of every
screen of the HMI, screen groups included, checked for faults TIA Portal draws and compiles without a
word. The screen's own events, each item's events and script animations are read, nothing else, and
each script is checked knowing its global definitions. Rules, each from a fault of the 0968 final project
or from TIA Portal's own definitions: `assignment-in-condition` (`if (man = true)`), `local-variable-write`
(`let p = Tags("X"); p = true;` leaves the tag as it was), `bit-function` (`SetBitInTag` sets a bit to 1
and takes no value, so `SetBitInTag(tag, 0)` switches nothing off; a warning on a Bool, an error for a bit
past the tag's width), `not-javascript` (`not(...)`, `and`, `or`), `missing-tag`.

**Security**: a script is project content, so data from outside. It is read one character at a time by
a lexer of our own, never run and never matched with a regular expression; past 100 000 characters it is
not read and says so. The test that guards this caught a quadratic rule (100 000 characters of `if (`
took 18 s) before it shipped; the rule is now one pass with a stack. Measured 2026-10-25: TIA Portal V20
ships no readable list of the Unified system functions (`Data\Hmi\Scripting\Utah-Functions.en.xml` is
classic WinCC's, with no `SetTagValue`; the Unified model is an undocumented binary), so function names
are not checked rather than checked against the wrong list, and the bit-function rule cites that classic
definition for what it is.

`/code-review high`: ten findings, all fixed — a comment-only script made the whole check fail; a
screen's own events were not read; global definitions were checked apart from their script (false
errors, a missed local write); a computed template tag name was called missing; the local-write rule
flagged a read-modify-write and missed `HMIRuntime.Tags`; the double-bracket idiom and functions passed in
a condition were errors; a regular expression holding a quote swallowed the rest of the script; every
property of every item was read to find the scripts; the main method broke the size rules; this entry.

Tests: Governance 636/636; `Test52UnifiedScriptCheck` 5/5 against TIA Portal V20 (the four faults of the
0968 project drawn and found with screen, item, event and line; a clean screen with none; every screen;
a missing screen); `Test44`, `Test46`–`Test48` with the shared screen lookup, 31/31 together. Not run yet on the 0968
copy itself: the rebuilt server could not connect to TIA Portal, most likely waiting on its Openness
permission prompt for the new executable.

### Unified alarms — 2026-10-25, branch `work/unified-alarms`

`CreateUnifiedAlarms` and `GetUnifiedAlarms` (two new tools): alarm classes with priority, state machine
and the colours of their four states; discrete alarms raised by a bit of an HMI tag on a rising or
falling edge; analog alarms comparing a number tag with a value; text, info text, origin, area, class
and priority on each. All or nothing, like `CreateUnifiedTags`, and read back in the shape it takes.
HMI-COVERAGE row R1.

Measured on V20 by three probes on a copy of the 0968 final project (never saved): the 18 system
classes can be neither renamed nor deleted, a class name is unique in any case, priorities run from 0
to 16. **A discrete alarm takes only a bit string (Bool, Byte, Word, DWord, LWord), an analog alarm only
a number (any integer type, Real, LReal)**: every other pairing, a PLC-linked Int under a discrete
alarm included, compiled as "The data type of the tag is not permitted for this type of alarm". A bit
past its tag's width is refused by Openness; a tag and bit raising two alarms, a missing trigger tag, a
missing class and an analog value outside its tag's type are taken by Openness and refused only by the
compile, so the tool refuses them first. Texts must be formatted text (a plain one is "an invalid
format"). Deleting a class that alarms use succeeds and leaves them naming a class that is gone, so the
tool never deletes one. The class project itself turned out to hold 24 discrete alarms the 2026-10-17
survey had counted as none, since it could not read Unified alarms then.

`/code-review high`: ten findings, all fixed — a part of a list TIA Portal refused came back as an
operation failure naming no alarm (now a bad request naming it); the checker read the HMI's alarms once
per alarm (now once); the undo was a copy of the tag writer's (now one `UnifiedRollback` for both); a
colour that is not opaque lost its alpha; the plan line left out state colours, info, origin and area,
though it is the only record; an LInt value past 2^53 would be rounded by the double TIA Portal keeps
it in (now refused); a value check used an exception for control flow (now `UnifiedTagValues.Problem`);
the empty formatted text was a magic string; the shared tag-and-bit refusal read as garbled; an unknown
trigger mode would have read as a rising edge.

Tests: Governance 588/588 (the type rules caught that a Byte, Word, DWord or LWord counts as a number
for limits but not for an analog alarm); `Test51UnifiedAlarms` 15/15 against TIA Portal V20 (classes
and alarms read back, an alarm control drawn and compiled with only the known messages, seven refusals
of what the compile would refuse, a bit raising another alarm, a system class name, the undo of a class
and alarms when TIA Portal refuses one); `Test16` with the new refusal; with `Test45`, `Test48` and `Test50` (the tag writer moved onto the shared undo), 89/89. On the 0968 copy through the MCP
over stdio: its 24 alarms read, a class, two discrete alarms on PLC Bools and an analog one on a PLC Int
created, two refusals, and the station compiled 0/0. To confirm on V21.

**Next:** the user's commit; then a checker for Unified scripts (the four defects found in the 0968 final
project), then working with TIA Portal open (A4). Still open in R1: alarm groups, alarm parameters,
acknowledgement tags; R2 (PLC alarms on the HMI).

### Unified tag settings, arrays, groups and system tags — 2026-10-25, branch `work/unified-tags-complete`

`CreateUnifiedTags` takes per tag a comment, a start value, retention, a WString's length, limits
(constant or held by another tag), and for a linked tag its acquisition, linear scaling and substitute
value; internal arrays (`Array [0..n] of T`); and new tables as `Group/Subgroup/Table` paths, creating
the missing groups. `GetUnifiedTags` reads all of it back in the same shape, plus `tableGroups` and the
HMI's `systemTags`. HMI-COVERAGE rows T4–T9.

Measured on V20 by six probes (outside the repository), the linked half on a copy of the 0968 final
project, the one class project at hand with an integrated connection (Openness cannot create one, so
no test project has it). **Thresholds cannot be created** ("New thresholds are not supported", internal
and linked). **An acquisition cycle is a named object**: Openness takes any name and only `T100ms`,
`T250ms`, `T500ms`, `T1s`, `T2s`, `T5s`, `T10s` compile, of 24 tried; cyclic continuous compiles as
invalid on an S7-1200 connection, so only cyclic on use and on demand (no cycle) are offered.
Acquisition, scaling and the substitute value are disabled fields on an internal tag, retention on a
linked one, limits on Bool and text tags. Openness takes, and only the compile refuses: crossed limits,
a value outside the type, `true` for a Bool (0 or 1 only), `1,5` for a Real, a limit tag that does not
exist or is of another data type, a flat scaling range, a cycle that does not exist. Each is refused by
the tool before anything is written (the limit tag's type once every tag exists, since TIA Portal fills
in a linked tag's type; a mismatch undoes the call). Table names are unique on the whole HMI, groups or
not; deleting a group deletes its tables and tags; a user tag named like a system tag is created
without a word, so the tool refuses it. Internal arrays are one-dimensional from 0; PLC arrays, UDTs,
one element and one member link by `plcTag` path.

`/code-review high`: ten findings, nine fixed — a tag whose table path was not the table's own landed
in the default table without a word (a table is now found by its name, unique on the HMI, and a path
written with it must match); an array bound too long or in non-ASCII digits threw a raw exception; a
failing delete of a half-made tag replaced the refusal and went unnamed; a WString start value that
looked numeric read back as a number and an LReal limit beyond a decimal as a tag name (values now read
back by the tag's type); LInt and ULInt limits compared as doubles; a default acquisition was written for
every linked tag; scaling was not refused on a linked non-numeric tag; the read tool promised a shape
`tagType` and thresholds are not part of; the limit-tag walk was written twice. The tenth, STATUS not
updated, was this entry, written while the review ran.

Tests: Governance 518/518; `Test50UnifiedTagSettings` 13/13 against TIA Portal V20 (settings read back,
Real/Bool/text values, an array, compiled with only the known messages, nested groups and their undo, a
group reused, a table path that is not the table's, a table name taken in another group, system tags
read and their names refused, a missing limit tag, a limit tag of another type); `Test16`, `Test45`,
`Test48` unchanged, 73/73 together. The linked half verified through the MCP over stdio on the 0968
copy, never saved: six linked tags with every setting read back, five refusals (a substitute that does
not fit, crossed limits, limits on a UDT, a limit tag of another type, scaling on a Bool), and the
station compiled 0/0. To confirm on V21.

**Next:** the user's commit; then Unified alarms (rows R1, R2), then a checker for Unified scripts (the
four defects found in the 0968 final project), then working with TIA Portal open (A4).

### Unified text lists — 2026-10-25, branch `work/unified-text-lists`

`CreateUnifiedTextList` and `GetUnifiedTextLists` (two new tools) and a `list` animation on
`DrawUnifiedScreen`: HMI-COVERAGE rows T10 and A9 (text). A symbolic IO field shows a list through its
own `ResourceList` property; a text through `{"property": "Text", "tag": ..., "list": ...}`.

Measured on V20 by three probes (outside the repository), the third on a copy of the class project
0967-unified-01: **a Unified text list has no `Create` and no entries in Openness V20**; the composition
only exports and imports YAML files, two per list (`<name>.hmi.yml` with the entries, and
`<name>.TextLibrary.hmi.yml` with the texts per language). The texts of every list live in one library,
`MyTextLibrary`, which TIA Portal renumbers on import, and exporting any list writes every list. An
entry needs `FromValue` and `ToValue` (with `Value` alone it is imported with no value and compiles as
"The type of the entry is invalid"); a value of 0 is exported with no value fields at all. **A list
holding a range of values is imported as a list with no entries, and `Import` still answers `true`**,
so ranges are not offered, and every write is exported again and compared with what was asked: when
TIA Portal kept something else, a new list is deleted and a replaced one imported back from the backup
taken first (both undos run against TIA Portal in `Test49`). A symbolic IO field's `ResourceList` and a
resource-list dynamization take a list that does not exist without a word, so drawing refuses one.
There are no graphic lists for Unified in Openness V20 at all. The exported YAML is read with
YamlDotNet 18.1.0 (new dependency of `TiaMcpServer.Portable`, its latest stable), never by hand.

`/code-review high`: ten findings, all fixed — the undo of a replacement imports every list again,
so a replacement is refused when another list holds a range (TIA Portal would empty it), and the
restore is read back list by list; a failure between the import and the comparison undoes too; the
comparison goes by value, not by position; a `list` animation missing its tag or list counts as lost;
row A8 corrected; a scratch directory that cannot be deleted is logged, not thrown; a failing undo is
reported with where the backup is; a parameter object; a list spelt otherwise than an existing one is
refused; YAML null and boolean words are refused as names. Not run against TIA Portal: the refusal of
a replacement next to a list holding a range, since such a list can only be made in the editor (an
import empties it). Texts TIA Portal adds to the shared library stay there after an undo: Openness V20
cannot delete them.

Tests: Governance 473/473; `Test49UnifiedTextLists` 10/10 against TIA Portal V20 (read back, a second
list leaving the first alone, entries in descending order, replacement with its backup, another
spelling refused, both undos, field and text drawn, read back, redrawn and compiled with only the known
messages, a missing list refused); `Test16`, `Test44`–`Test48` unchanged and passing. To confirm on V21.

**Next:** the user's commit; then row T (thresholds and scaling, tag groups, system tags) and the
classic atlas.

### Unified process displays — 2026-10-25, branch `work/unified-consolidation`

No new drawing code: HMI-COVERAGE rows A3 (horizontal and vertical movement: `Left`/`Top` linked),
A4 (rotation: `RotationAngle` linked), A6 by a bit (a range animation on `Enabled`) and A7 (a bar and a
gauge on `ProcessValue`, scale limits `BeginValue`/`EndValue` set away from their defaults or linked)
are drawn with what already existed. `Test48UnifiedProcessDisplays` settles that TIA Portal V20 takes
them, reads them back unchanged and compiles them with nothing but the known encrypted-transfer
password errors and the unconnected network card's warning, every message in the project counted
(3/3). The property names were read from the Openness V20 types by reflection in a throw-away
PowerShell session; the test's remarks list them. The `DrawUnifiedScreen` description, which LLM
clients read, now names these links. Rows T3, T4 and T5 said Open for Unified, though Unified tags
were measured on 2026-10-22, and are corrected; T3's PLC link is a probe result, not a test.

`/code-review high`: nine findings, all taken — claims nothing backed removed (rotation centre,
expression-driven movement), T3 reworded, values set away from defaults and `StraightScale.EndValue`
linked, every compile error and warning counted, dates, the status word `Measured` for what ran against
TIA Portal, this entry, and the four read-back tests made one. Open: diagonal and expression-driven
movement, the rotation centre, and A6 by authorisation, which waits for users (row R).

**Next:** the user's commit; then text and graphic lists (A9: the state shown as text, a resource-list
dynamization, which needs a probe of how Openness creates Unified text lists), row T (thresholds,
scaling, tag groups, system tags) and the classic atlas.

### Unified animations — 2026-10-25, branch `work/unified-animations`

`DrawUnifiedScreen` gives items `animations`, one per property: a **range table** on a tag (a value
per closed range of whole numbers — the pilot light red on 0 and green on 1, `Visible` false/true — and
a colour range may flash with a rate and an alternate colour), a **flashing** colour tied to no tag,
and a **script** returning the value on a trigger (automatic, a named cycle, or a tag list). HMI-COVERAGE
rows A1, A2, A5 and the script part of A8.

Measured on V20 by three probes (outside the repository): a range bound takes only a 16, 32 or 64-bit
integer, on every tag type including Real, and never null; TIA takes reversed and overlapping ranges
without a word (refused here); a property holds one dynamization and creating a second replaces the
first silently (a property both in `tags` and `animations`, or animated twice, is refused); `Text` and
`Alignment` refuse a dynamization, which only TIA knows; flashing is refused on `Visible`; Openness lists
an item's dynamizations in an order of its own, so the reader sorts them by path. **Creating a
`MappingTableEntrySimple` — in a range or an expression table — ended the TIA Portal session**, the
second such trap after `GetAttributeInfos()` on an `HmiTag`; the code never creates one.

Because only TIA knows some refusals, every animation and event script is now **rehearsed on a
throw-away screen** (`UnifiedRehearsal`) before the real one is touched; the screen is deleted again
and the tests check it is gone. Fixed on the way: the backup read a tag link with a range table as a
plain link, so a redraw lost the table without a word. The backup now keeps range tables, flashing and
scripts; anything else (single-bit, bitmask and expression tables, formulas, indirect addressing,
resource lists, unlisted triggers, a screen's own dynamizations) refuses a redraw, and so does a backup
that the description reader or the item checks would refuse when drawn back.

`/code-review high`: ten findings, nine fixed (backup checked by drawing it through the reader, an
allow-list of triggers, whole-number bounds only, the property's own name given to Openness, the
screen-group check before the rehearsal, screen dynamizations refused, a non-text `rate` refused, one
resolution and named constants, this entry); left — the item's parts are walked three times during a
redraw's checks (a cost, not a fault). Tests: Governance 435/435; `Test44`–`Test47` 30/30 against TIA
Portal V20, `Test47UnifiedAnimations` compiling every kind. To confirm on V21.

**Next:** the user's commit; then row T (thresholds, tag groups, system tags), movement (A3) and
rotation (A4), and the classic atlas.

### Unified events — 2026-10-23, branch `work/unified-events`

`DrawUnifiedScreen` gives items JavaScript events: named functions (`setBit`, `resetBit`, `setTag`,
`changeScreen`) written as the runtime calls measured that day, or a script as given; functions on
one event run in order in one script (TIA Portal takes one handler per event). Measured on V20 by a
probe: the script setter takes broken JavaScript silently, so every script goes through
`SyntaxCheck()` and a broken one is refused as InvalidParams (the test fails with the check removed). The check runs on a throw-away screen **before anything is drawn**, and it is more than syntax: it resolves the screens a script names (measured 2026-10-25, "The object HmiScreen with the name 'Drawn' was not found"), so a new screen's own name is used for that holder;
an event the item's type lacks is refused before anything is drawn, naming the events it has.
`GetUnifiedScreen` reads events back and the backup keeps them, so a screen with item events is
redrawn (property events and a screen's own events still refuse a redraw). Names go into JavaScript
string literals escaped, control characters as `\uXXXX`. A redraw is also refused when an existing item has an empty or broken event script, which its backup could not draw back. `/code-review high`: ten findings, nine fixed (the tenth, handler state other than its script, does not exist: a V20 handler holds an event type and a script only). Tests: Governance 388/388; `Test44` 11/11, `Test46UnifiedEvents` 5/5 against TIA Portal (the scratch screen is checked to be gone). To confirm on V21.

### Classic HMI events — 2026-10-23, branch `work/hmi-classic-events`

`GenerateHmiScreen` gains the `release` event and the `setBit` and `resetBit` functions, written as a
button of the class project 0967-HMI_PROCÉS has them (SetBit on press, ResetBit on release, one `Tag`
parameter); the events match that export element for element (`HmiScreenGenerationTests`, Spec
129/129, and the test fails when the mapping is broken). `HMI-COVERAGE` rows E1 and E2 had claimed
release, SetBit and ResetBit before they existed; corrected. Everything here is from V20 exports and
is to be confirmed on V21 (the user's virtual machine).

Tests 2026-10-23: Spec 133/133, Governance 363/363, `Test40Hmi` 23/23 (the jog button imports and compiles with only the known start-screen error and no warning). `/code-review high`: ten findings; fixed — `setBitWhilePressed` refused on release and click (an unmeasured pairing), error-case tests, warnings asserted, one compile-error helper in `Test40`, named constants, docs; left — `Test40Hmi` is over 300 lines (it was before this branch; to split), the tool description is still a hand-written list, and SetBit's tag type is checked only by the compile.

**Next:** the user's commit; then Unified events (probe of 2026-10-23: event scripts are JavaScript, one per event, `SyntaxCheck()` is the only check — the setter takes broken code).

### HMI connections, PC compile and Unified tags — 2026-10-22, branch `work/hmi-connections`

Measured with throw-away probes (outside the repository) and on a copy of a class project:

- **H8 done:** a PC station had no interface at all; `AddPcStation` now plugs the class's network
  card (`IE general` V8.2, slot 2, `IE general_1`) and the station joins the PLC's subnet (`Test43`).
  Its node starts at 192.168.0.1, the S7-1200's default too: set its address after connecting.
- **H9/H10: Openness V20 cannot create the integrated connection**, classic or Unified (Unified
  `Partner`/`Station`/`Node` are read-only; joining a subnet creates none). It is made once by hand.
  Through it, a new Unified tag links by name: `Connection` then `PlcTag`, and TIA Portal fills in
  PLC, type and address. Driver connections can be created (`SIMATIC S7 1200/1500` or `300/400`) but
  link no symbolic tag. Traps: `Connection` accepts a connection that does not exist; and
  **`GetAttributeInfos()` on a new `HmiTag` ends the TIA Portal session**.
- **H6/H7 compile measured** (`Test43`): RT Advanced lacks only its start screen, Unified PC (with a
  start screen) only the encrypted-transfer password — neither settable through Openness V20.
- **Unified tags (T):** `CreateUnifiedTags` (guarded, all or nothing, undo reports anything it could not remove) and `GetUnifiedTags`; internal data types measured (`UnifiedTagDataTypes`). TIA Portal takes almost any tag name and refuses only names over 128 characters (measured 2026-10-23); a trailing space is dropped silently.
- Tests 2026-10-23, after `/code-review high` (ten findings, all fixed or answered: connection and table written with their own spelling, undo that reports leftovers, TIA refusals as InvalidState, the card's absence from the catalogue as InvalidState, the plan naming every tag): Governance 363/363; `Test16`, `Test43`, `Test45` 67/67.

**Next:** the user's commit; then the atlas and the rest of row T (thresholds, groups, system tags).

### HMI devices — 2026-10-20, branch `work/hmi-devices`

The user set the HMI bar on 2026-10-20: **everything** classic WinCC and WinCC Unified can do, and
every device that carries a screen. The checklist is the new `docs/HMI-COVERAGE.md` (rows H, T, C,
U, A, E, R, S), built from the Openness API documentation (about 600 HMI types), the class corpus and
this repository; waves D and U in `ROADMAP.md` point to it. The order it sets: devices, tags,
drawing, animation and movement, events, runtime features, simulation — classic and Unified side by
side.

**Done on this branch, measured against TIA Portal V20:**

- `FindCatalogEntries` (H11): searches the hardware catalogue by order number or product name and
  returns the exact `typeIdentifier` to create; capped at 100 entries and says when it cut. The first
  search of a session loads the catalogue (31 s), the next ones take 0.1 s. `Test42HardwareCatalog`,
  `CatalogSearchTests`.
- The class devices added from catalogue identifiers (H2–H5): 1215C V4.7, 313C-2 DP V2.6, TP900 and
  TP1200 Comfort 17.0.0.0, MTP700 Unified Basic 20.0.0.2 (`6AV2 123-3GB32-0AW0`, identified through
  the catalogue). Only the S7-1500 had been added before.
- `AddPcStation` (H6, H7), guarded: a PC station is the rack `System:Rack.PC` with the HMI runtime
  plugged in **with an empty name** — a real name fails with "The name could not be set", `null` with
  "may not be null" — and TIA Portal names it `HMI_RT_1`, read-only. Only the two runtimes measured
  are accepted, by exact identifier (`PcHmiRuntime`): WinCC Unified PC `6AV2 155-xxxxx-xxxx/20.0.0.2`
  and RT Advanced `6AV2 104-0xxxx-xxxx/17.0.0.0`, because a failed plug followed by another once took
  TIA Portal down; another version is added once measured. A failed plug deletes the empty station
  and says so. `Test43PcStations`, `PcHmiRuntimeTests`, refusal in `Test16GuardedWrites`.
- Review of 2026-10-21 (`/code-review high`), fixed: `PlugModule`, `MoveModule` and `CopyModule`
  refuse a PC station's rack in the shared path (`ModulePlugger`), so the crash path is closed for
  every tool and not only avoided by `AddPcStation`; `FindCatalogEntries` points PC runtimes at
  `AddPcStation`; `ResolveCompileTarget` (U1) names a Unified station by its full path, groups
  included, has its decoration block and lists each PLC program once.
- Second review, 2026-10-21 evening, after the drawing work ran (`/code-review high`, ten findings,
  all fixed): a Unified screen is **not redrawn when its backup could not put it back** — events,
  scripts, dynamizations other than tag links, items of a type not drawn, unreadable properties
  (`UnifiedBackupCoverage`, `UnifiedBackupCheck`); a screen inside a screen group is read but not
  redrawn; colours keep their alpha (`R, G, B, A`); a tag link on a part without links is refused
  before anything is deleted (no V20 part lacks them, so it guards later versions); the walk of
  parts and the names not walked are one definition (`UnifiedPropertyTree`). Classic: shapes, lines
  and groups refuse fields they have nowhere to write (`HmiFieldsNotTaken`) — a line's colour no
  longer also writes a `ForeColor` TIA Portal does not know; a line of no length is refused; buttons
  and fields on two layers are refused, their tab order across layers not being measured. A Unified
  station whose name holds `/` is refused for compiling, since the policy could not name it apart.
- Trap worth remembering: a PowerShell probe passes `$null` to a `string` parameter as `""`, so the
  probe said "null works" when it was the empty string that worked. The C# test caught it.

Tests run 2026-10-20: Governance 258/258; `Test42` 8/8, `Test43` 4/4, the two `AddDevice`/`AddPcStation`
refusals in `Test16`.

Tests run 2026-10-21/22, after both reviews and the drawing work: Governance 348/348, Spec 128/128,
OPC UA 33/33; the TIA suite `Test16`, `Test40`–`Test44` 97/100 on the last full run, the three
failures all in `Test44` and all from the new backup check (below), then `Test44` 11/11 on its own
(5 min 38 s). No orphan TIA Portal. The backup check met two Openness facts while running: item
types declare `EventHandlers` again, so `GetProperty` throws `AmbiguousMatchException`, and the
hidden base getter fails on the derived object (`HmiCircle.EventHandlers` on an `HmiCircleSegment`);
only the most derived declaration is read.

**H8–H10, read from the V20 API reference 2026-10-21, nothing measured yet:**

- H10 (Unified) has an API: `HmiConnectionComposition.Create(name)` and the connection's `Partner`,
  `Station`, `Node`, `CommunicationDriver`, `InitialAddress` and `DriverProperties`.
- H9 (classic) has none for the integrated connection a class project uses: no `Create`, only a
  SimaticML `Import`, and integrated connections are not exported. Whether connecting the panel to
  the PLC's subnet, or linking a PLC tag, makes TIA Portal create one is what is to be measured.
- H8 for a PC station: its rack holds only the runtime, no network interface, so a PC needs a
  network module (IE general) plugged in. `PlugModule` now refuses a PC station's rack, so that
  plug will belong in `AddPcStation` once it has been measured.
- A probe that measures all three in a throw-away project was written outside the repository
  (`probe-hmi-connections.ps1`, kept by the user); its log decides the design.

**Drawing, 2026-10-21 — built and run against TIA Portal V20 the same day:**

- **WinCC Unified, through its object model.** `DrawUnifiedScreen` draws a whole screen from JSON —
  35 item types (12 shapes, 13 widgets, 9 controls, the screen window), each drawn, read back,
  drawn again unchanged and compiled with no error, any
  property by Openness's own name, parts as `Font.Size`, texts in the editing language, points of
  polylines and polygons, properties linked to existing HMI tags, the start screen.
  `GetUnifiedScreen` reads one back in the same JSON, which is also the backup (a Unified screen has
  no export). `GetUnifiedItemTypes` lists every property of every type from the installed Openness.
  The whole description is checked against the Openness types and the HMI's tags before anything
  changes. Code in `src/TiaMcpServer.Portable/UnifiedScreens/` and `Portal`'s
  `PortalUnifiedScreens.cs`; tests `UnifiedScreenDescriptionReaderTests`,
  `UnifiedPropertyConverterTests`, `UnifiedItemTypesTests` (no TIA) and `Test44UnifiedScreens`, whose
  round trip redraws every writable property of every type. **Measured while running it:** a
  multilingual text is stored as XHTML, `<body><p>…</p></body>` — plain text is refused as "an invalid
  format", so it is wrapped and unwrapped (`UnifiedRichText`); circles, ellipses and their arcs and
  segments have no `Left`/`Top`, they are placed by `CenterX`/`CenterY`; a polyline's point list may
  not drop below two, so new points go in before the old ones come out; a flags enum reads back as
  `"A, B"` and is taken that way; `HmiLabel` exists in Openness but `Create` answers "Not supported",
  so it is refused; `HmiToggleSwitch.HotKey` and `HmiTouchArea.ShowFocusVisual` have setters TIA
  Portal refuses (`UnifiedRefusedSetters`). Not done: faceplate and custom-control
  containers, lists of parts (thresholds, trend areas, selection items), events and scripts, screen
  groups, creating Unified HMI tags.
- **Classic WinCC, from the class exports.** `GenerateHmiScreen` gains `rectangle`, `circle`,
  `line`, `graphicView`, `group` and `layer`, with the XML taken from the class projects' own exports.
  The overview screen now matches its export completely (the logo was the last difference) and the
  teacher's `principal` differs only in the symbol-library group. Groups holding buttons or fields are
  refused: the teacher's one has a tab index whose rule is not measured. Shapes, a group and a
  second layer import and compile in `Test40`; measured there, a line along an axis has a box of size
  0 across it — height 1 is refused and TIA Portal ends the project session. Everything the class
  projects do not contain needs the feature atlas: `docs/HMI-ATLAS.md` lists the 16 screens to draw
  once by hand.

**Next:** the second review round and the user's commit; then the probe, H8–H10 from what it
records, the compile half of H6/H7, then tags (T).

### Everything still open, in priority order, with progress — 2026-10-14

The list the user asked to keep in one place. The broader study of what a company-grade tool needs
is `docs/ENTERPRISE-READINESS.md`, and the plan that finishes all of it, in waves A to J with a
"done when" for each item, is "Completion plan" in `docs/ROADMAP.md`. Percentages are estimates of the work, and anything built but
never run against TIA Portal counts for less than half.

**Now, in this order:**

1. ~~Edge bug in the LAD generator~~ — done, measured in TIA Portal, merged as PR #43.
2. ~~MCP tools `CreateProject`, `AddDevice` and `DeleteBlock`~~ — on
   `work/project-device-block-tools` (2026-10-14), tested against TIA Portal and reviewed. Pending:
   the user's commit.
3. HMI, classic WinCC. **Built and tested against TIA Portal 2026-10-14:** `GetHmiInfo`,
   `ExportHmi`, `ImportHmiScreen`, `ImportHmiTagTable`, `ImportHmiTextList`, `GenerateHmiTags`,
   `GenerateHmiScreen`, `CompareHmiScreens`, and `CompileSoftware` on an HMI path (ROADMAP D1–D4).
   **Still to do:** symbol-library graphics and groups in the generator; the documentation (WinCC
   Comfort/Advanced manuals, Openness HMI chapter) and the tutorials the user named (D5); a runtime
   screenshot compared with the teacher's picture (D6); ISA-101 style (D7); the panel simulated
   against PLCSIM (D8).
4. What the hopper exercise taught the generator: a global DB of `IEC_TIMER` members, network titles
   and comments through `.s7res`, calls from Main, one block per GEMMA state, the S7-1500
   `time_type` template.
5. `grafcet` skill: GEMMA model, check and drawing; labels that overlap on several outgoing
   transitions; forcing orders; the `transient-evolution` false positives; reading DB-member TON calls;
   the teacher's style of 2026-10-15 (lamps as memory with S/R). The clean GEMMA and chart drawings of
   2026-10-15 came from a throw-away script, not from the skill (ROADMAP C3, C4, C8).
6. Classic S7-PLCSIM V20, so that S7-1200 class projects can be simulated (undocumented gRPC).

6b. **Requested by the user 2026-10-15: work while TIA Portal is open** in her window, without
   asking her to close the project. `Connect` attaches to the first TIA Portal process, not to the
   one holding the project, and `OpenProject` fails on a project another instance has open.
   ROADMAP A4.

**Then:**

7. Phase 5b blocking criterion: install from the artefact on a machine that never built the project;
   (the server reporting its own version and 0.0.20 registered in Claude Code are done, 2026-10-17).
8. Web platform phase 4: the teacher signing in from another machine; phase 5 extras.
9. Phase 9: measure OPC UA against PLCSIM Advanced and a real S7-1500; subscriptions.
10. Phase 10: FBD/STL/GRAPH, technology objects, alarms and text lists, libraries and master copies,
    project compare, GSD devices (left over from phase 7). WinCC Unified is its own wave, U, and
    every other branch of TIA Portal is wave K (2026-10-17).
11. Knowledge layer stages 0, 2, 2b, 4 and 5 — none authorised yet.
12. Debt: second half of audit finding F5, F8–F12 (all low), the inherited `NoWarn` ledger in
    `TiaMcpServer.csproj`, methods over 30 lines.
13. TIA Portal V21 support, since the institut runs V21.
14. Phase 11, Workshop Mode, last and supervised.

**Progress:**

| Area | Progress |
|---|---|
| Phases 0–5 (download, governance, cell pattern, harness, dashboard, pitch) | 100 % |
| Phase 5b, deployment | 85 % |
| Phase 6, addresses, subnets, tag tables | 100 % |
| Phase 7, building the station | 90 % (GSD missing) |
| Phase 8, cross-references, watch tables | 90 % |
| Phase 9, OPC UA | 45 % (never measured against a Siemens CPU) |
| Phase 10, the rest of the surface | 15 % |
| Phase 11, Workshop Mode | 0 %, on purpose |
| Knowledge layer | 30 % (stages 1 and 3 of seven) |
| Web platform | 65 % |
| `grafcet` skill | 65 % |
| Gaps from the hopper exercise (2026-10-08) | 45 % (create, add device and delete tested in TIA Portal) |
| HMI, classic WinCC | 70 % (read, import, tags, text lists, screens with animations and events; imported and compiled in TIA Portal on internal tags; PLC-linked tags measured only on the teacher's project; shapes, graphic views, groups and layers imported and compiled 2026-10-21; the rest waits for the atlas) |
| HMI, WinCC Unified | 45 % (compile measured; drawing 35 item types and their properties measured 2026-10-21; faceplates, lists of parts, tags, events, alarms open) |
| Classic S7-PLCSIM for S7-1200 | 5 % |
| Debt and audit findings | 65 % |
| **The project as a whole** | **about 60 %** |

### 0.0.20 installed, WinCC Unified measured, the roadmap widened — 2026-10-17

Branch `work/roadmap-unified`, not committed: the docs below and ROADMAP U1 in code.

- **U1 done: `CompileSoftware` compiles a WinCC Unified HMI and returns every message.** Measured
  first: Unified software (`HmiUnified.HmiSoftware`) offers no services, the device item holding it
  has no `ICompilable`, only the device does — so a Unified HMI compiles with its whole station,
  hardware included (`PortalUnifiedCompile.cs`). **The policy is asked about what is really
  compiled:** `Portal.ResolveCompileTarget` names the station, and the guard's target is the station
  (`PC-System_1`), not the HMI path — asking about the HMI alone let a policy that named only the HMI
  make the station's hardware downloadable. A station that also holds a PLC program is refused
  **before** any plan exists, so it reaches the caller as bad input and not as a failed operation
  (`UnifiedStationCompileRule` in `TiaMcpServer.Portable`, three tests in
  `TiaMcpServer.Governance.Test`, two fail with the rule removed); the walk for PLC programs covers
  both `DeviceItems` and `Items`. The response names the station and says the hardware was compiled.
  `IsHmiTarget` became `IsHmi`, so a Unified compile is not written into the PLC compilation history
  (the classification is tested; the skipped recording is not). New asset `UnifiedProject.zap20`
  (1.6 MB, a copy of the class project `0967-unified_00`, archived without restorable data) and
  `Test41UnifiedCompile` (5 tests, asserting on project names, not on compiler wording, which follows
  TIA Portal's language): the screen's error comes back with its text, the station's hardware is
  compiled, the target is the station, and the tool's refusal names the station. Both compile tests
  fail with the Unified branch removed; both target tests fail with the target reverted to the HMI
  path. Tests: `Test41` + `Test40Hmi` + `Test16GuardedWrites` + `Test5McpServer` +
  `Test39CreateAndDelete` 109/109 against TIA Portal; governance 248/248; harness 305/305; build 0
  warnings. `/code-review high`, two rounds (governance is touched): 18 findings, 16 fixed; left are
  one retrieve per test (kept, the suite's rule is that tests share no state) and the unasserted
  recording skip above.
- **Measured on the way (for U2 and U3):** the class project's error was a script dynamization of
  the *screen's own* `OffsetLeft` with an automatic trigger and no tag (`var value; return value;`);
  `Devices.CreateWithItem` and `PlugNew` refuse every name for a Unified PC RT
  (`OrderNumber:6AV2 155-xxxxx-xxxx/20.0.0.2`) and a null name crashed TIA Portal; TIA Portal
  refuses to create a project under a path longer than 143 characters; the S7-1500 software
  controller of `TestProject1` cannot be plugged into a generic PC station.

- **Server 0.0.20 installed and registered in Claude Code.** Packed by `scripts/New-Release.ps1` from
  a clean detached worktree of `main` at `a2ff2bf` (the script refuses a dirty tree, and this branch
  has uncommitted docs), SHA-256 `6CB2FBB40AAF6B35AA1AC3FB718043C9DEDB1CC789C1065D8F359EAD00815E59`,
  unpacked in `C:\Users\mamem\tools\tia-station-mcp-0.0.20\` with the 0.0.19 `policy.json` copied,
  assembly version 0.0.20.0. Verified by starting it: the harness `mcpClient` and `toolContract`
  suites 7/7 with `TIA_MCP_SERVER` pointing at it. The audit trail starts empty there; 0.0.19's stays
  in its own folder. The policy does not yet allow any HMI target.
- **WinCC Unified, measured.** A Unified PC RT, even a new empty one, compiled as "Compiling aborted"
  or "errors: 3" with no error text in the Info tab. Compiling through Openness and walking the
  messages gave the texts: the encrypted-transfer password and its confirmation in Runtime settings,
  and no start screen. Fixed those, it compiled 0/0. Written down as wave U in `ROADMAP.md`.
- **The roadmap widened** at the user's request to every branch of TIA Portal: wave U (Unified,
  U1–U11) and wave K (K1–K16: communication, diagnostics, protection, more classic WinCC, UDTs and
  multi-instances, PLC tests, style guide, Version Control Interface, Add-Ins, study sheets, with
  Multiuser and Safety last; the MCP never writes safety logic).
- **Decided: local first** (`ROADMAP.md`, "Decisions taken", and F0): the daily screens run at
  `127.0.0.1` with no Docker and no sign-in; a desktop window, if wanted, wraps the same front end in
  Tauri; the shared web platform stays, optional.

**Also started 2026-10-17: the class corpus.** The user's external disk holds the year's class
material (61 TIA Portal projects of modules 0965, 0967 and 0968, the statements, her reports, the
MPS station manuals and data sheets). Extracted outside the repository to
`C:\Users\mamem\tools\class-corpus\raw` — class material and other students' work do not belong in a
public repository. A survey script (`C:\Users\mamem\tools\class-corpus\survey-project.ps1`) read all 63
projects headless, each on a copy: compiled, exported, counted. The result, `CLASS-STYLE.md` beside
it, describes how the class programs (one FC per GEMMA state, S/R steps, outputs in one block, a
watchdog timer per step, Catalan names) with numbers from the projects, the communication recipes
with their incidents, and a real defect in the final E3 project (five maintenance resets that compare
a counter with itself). This is ROADMAP K15 and K16; nothing of it is in the repository yet, and
feeding it to the knowledge layer is a stage for the user to authorise.

**Next:** decide with the user what of the corpus enters the knowledge layer and the generators;
then A4 (work with TIA Portal open).

### Server 0.0.20, and the version it reports — 2026-10-16

Branch `work/release-0.0.20`. PR #44 (project, device and block tools, the classic WinCC HMI tools)
is merged. Server 0.0.19 is the one registered in Claude Code, so ROADMAP A2 is done; the tools of
PR #44 reach Claude Code with 0.0.20.

- **The server reports its own version (ROADMAP A3).** `GetState` says it in its message and in
  `meta.serverVersion`, one copy, read once from the assembly; the version is set once, in
  `TiaMcpServer.csproj`.
- **The harness records it next to the executable's path**, in `runs.server_version`. The store
  moves to schema 3. The column is added in the version step both the harness and the dashboard go
  through, and only once the store is found migratable: a store about to be refused is not touched,
  and the dashboard can be the first to open an old one (both tested; the dashboard test fails with
  the fix removed). Runs of a schema 2 store keep their numbers and read as having no version. A
  server that reports none — 0.0.19 and before — is still run and recorded; a `GetState` that fails is
  said so on stderr. The dashboard API's list of runs carries the version; no view shows it yet.
- `/code-review high` found eight points; all fixed.
- Tests: harness 305/305; `Test5McpServer` 25/25 against TIA Portal, including
  `GetState_Always_ReportsTheVersionTheProjectFileSets`, which compares the version with the project
  file.

### Tests run, a TIA Portal crash found, and the review — 2026-10-14

Same branch, not committed. **All suites green:** `TiaMcpServer.Test` 357 passed, 0 failed, 4
skipped (the known `[Ignore]`s) on the full run before the review fixes, and `Test16`, `Test17`,
`Test4`, `Test39` and `Test40` again after them; `Spec` 103/103; `Governance` 245/245; `OpcUa`
33/33. The build has 0 warnings.

**Measured on the first run, against a class panel added to `TestProject1`:**
- The class panel's type identifier `OrderNumber:6AV2 124-0JC01-0AX0/17.0.0.0` is accepted.
- **Its HMI target is not at the device's name.** It sits on a device item TIA Portal names and
  numbers itself — `HMI_1/HMI_RT_2`, because the project already had `HMI_0/HMI_RT_1`. Fixed with
  `GetSoftwarePaths` (every software path of a device or project, as the lookup resolves it), used by
  `AddDevice`'s answer, and the "no HMI found" refusal now lists the HMI paths that exist.
- A panel created from nothing has **no screen** and **no connection to a PLC**; neither does
  `TestProject1`'s own panel.
- **Importing an HMI tag table whose tags name a connection the panel lacks threw
  `NonRecoverableException`, and TIA Portal disposed of the open project:** every later call failed
  with "Access to a disposed object". The test host died with it. Fixed in two ways:
  - **Every HMI import is now checked before TIA Portal sees it** (`RequireKnownLinks`, with
    `HmiDocumentLinks` reading every `@OpenLink`): HMI tags, screens, templates, text and graphic
    lists, cycles, connections and pictures must exist on the panel. **A kind of link not known is
    refused** (fail closed); data types and PLC tags are the two let through. Connections and
    pictures cannot be listed through the API — integrated connections are not in
    `HmiTarget.Connections` and are not exported, says the Openness help — so the evidence is the
    panel's own export, just written by the backup. Consequence, kept on purpose: on a panel where
    no tag uses the connection yet, `GenerateHmiTags` refuses; the refusal says to link one PLC tag
    in TIA Portal first.
  - When TIA Portal ends the session anyway, the HMI writes and `CompileSoftware` forget the
    project and say so (`ForgetEndedSession`) instead of using a disposed object.
- **A classic screen's number cannot be read through the API** ("'get_Number' is not supported"),
  so it is read from the backup's export (`HmiScreenNumbers`).
- **The generated screens compile.** Buttons, a flashing pilot light with visibility, an I/O field
  with a multi-range appearance and a visibility animation, a symbolic field with its text list and
  an animation, and a date/time field, on internal HMI tags imported first: the HMI compiles with no
  warning and one error, "A start screen has not been configured", from the runtime settings of a
  panel created from nothing. `Test40Hmi` asserts exactly that.

**`/code-review high` found ten points; all ten are fixed**, each with a test where one can be written:
two animations of one kind on an item (and a pilot light's own) are refused; links of kinds not
checked are refused (the picture of the class overview's logo was one); the first-tag-table refusal
explains itself; `AddDevice` refuses a name any device or device item has, in any group; software
paths leave out station names holding `/`; a screen regenerated without a number keeps its number,
and a number another screen has is refused before the import; `CompileSoftware` forgets an ended
session and does not record HMI compiles in the PLC compilation history; `CreateProject` records
itself in the project history; the asset glob uses `Update` as the other test project does. Left as
they are: three read tools reuse `ResponseNetworkTopology`; `CreateProject` refusing an open project
inside the guard is audited as a failed plan; `ReadHmiTags` keys tables by name only, not folder;
a `GenerateHmiTags` that writes nothing still records its backup directory.

**A second `/code-review high` round, since the fixes touch the safety checks, found ten more; all
ten are fixed and the affected TIA classes pass again (126/126, `Spec` 106/106):** `CompareHmiScreens`
now tells sibling objects apart by position, so an inverted pilot light is a difference (the test
fails with the fix removed); PLC tags are checked too, against every PLC tag table, so a hand-written
table naming one that does not exist is refused; `GenerateHmiTags` checks that the import brought
the table in; `AddDevice` also sees ungrouped devices; a program with no memory tag is told so
instead of "every memory tag already has an HMI tag"; each item kind takes only the events measured
on it (buttons press and click, symbolic fields change) and any other item given events is refused
rather than losing them; `CreateProject` refuses a name holding a path; `ImportHmiScreen` applies the
same screen-number rule as `GenerateHmiScreen`; the panel's export is read once per write; and the
exporter lets an ended session and process failures through instead of recording them as one item
failing.

### HMI animations, events, symbolic fields — 2026-10-14

Same branch, not committed, 0 warnings. Ninety-eight tools. The user asked for "super functional
and perfect" AI-generated HMI screens, starting with generic animations.

- **Animations on every item kind**, through an `animations` list: `appearance` (any number of value
  ranges, each with background, text colour and flashing) and `visibility` (one bit, shown or hidden).
  The pilot light is now a shorthand for a circle with those two. Both shapes are the class exports';
  **whether TIA Portal accepts each on each item kind is not measured** — `Test40Hmi` imports a
  symbolic field with an appearance animation.
- **Events.** A button takes `events`, any number of functions on `press` or `click`, run in order,
  besides the short `press` form; a symbolic field takes `change`. Functions: `setBitWhilePressed`,
  `setTag`, `activateScreen`, `activatePreviousScreen`, `activateScreenByNumber` — all five, and the
  three events, read from class exports.
- **New item kinds:** `symbolicField` (a text from a text list chosen by a tag's value) and
  `dateTime` (the panel clock: time, date or both). Font style (`Bold`, `Regular`) joins size.
- **`GenerateHmiTextList`**, guarded, panel backed up first: one text per value. A screen whose
  symbolic field names a text list the panel lacks is refused before anything is written.
- **Measured offline:** `hmi_prova1`'s screen overview, described in JSON, matches its export item for
  item but for the logo image; its screen-names text list comes out **identical**. Both are test
  assets beside the teacher's `principal`.
- **Learnt from the Openness help** shipped with TIA Portal (`Help/en-US/TIAPortalOpennessenUS.zip`):
  a screen import is cancelled when its size does not match the device's, and a screen without a
  number gets a free one — so the description's `number` is now optional. The help does not list animation kinds; what it says about classic screens
  is that "all animations configurable for screens are imported".
- **Still unmeasured, to be measured with the probe on a copy of a class project:** operability
  (enabling an item by a tag), movement, multi-bit appearance, the `Release` event, other system
  functions, graphic I/O fields, images and symbol-library graphics, groups, and whether
  regenerating a screen with the same number is accepted.
- Tests: one refusal in `Test16GuardedWrites`, two in `Test40Hmi`, and 18 more without TIA Portal
  (`HmiAnimationTests`, `HmiEventTests`, `HmiTextListDocumentTests`, one in
  `HmiScreenGenerationTests`).

### The HMI screen generator — 2026-10-14

Same branch, not committed, 0 warnings. Ninety-seven tools.

- **`GenerateHmiScreen(hmiPath, folderPath, description)`**, guarded, panel exported to the backup
  first. The description is JSON: a screen `name`, `number`, `backColor`, and `items` of five kinds —
  `button` (`press`: `setBitWhilePressed`, `setTag`, `activateScreen`), `ioField`, `text`,
  `pilotLight` (colours at 0 and 1, `flashing`, `visibleTag`) and `bar`. Every item needs `left` and
  `top`; size, name, colours, font size and alignment are optional. An unnamed item is named as TIA
  Portal names a new one (`Button_1`, `Circle_1`). An incomplete description is refused before the
  guard, naming the item.
- **Every tag a screen links to must already be an HMI tag on the panel**, or nothing is written and
  the refusal names them; `GenerateHmiTags` is the fix. A navigation button to a screen not on the
  panel yet is reported, not refused: two screens that lead to each other are generated one first.
- **Style.** Each kind is written with the full attribute set TIA Portal gives a new item, read from
  the class projects (`HmiItemStyle`), so a generated screen exports like a drawn one. The nine class
  buttons are identical, so that style is TIA's own.
- **`CompareHmiScreens(referencePath, candidatePath)`** compares two exported screens item by item,
  by object name: every attribute, text, event, animation and tag link that differs. Reads files
  only. **Measured offline:** the teacher's `principal`, described in
  `tests/TiaMcpServer.Spec.Test/assets/hmi/principal-description.json`, differs from her export
  only in the screen size (left to the panel on purpose) and in the group holding a symbol-library
  graphic, which the generator does not write (its content is an opaque `OcxState` blob).
  `HmiScreenGenerationTests` asserts exactly that list. **The reference asset is an export of the
  teacher's class project** (its `DocumentInfo` block removed); the user should confirm it may be
  committed.
- **Not measured:** that TIA Portal imports a generated screen with every attribute written out, and
  that the HMI then compiles. `Test40Hmi` generates one and checks it lands on the panel; compiling
  needs a PLC connection the test panel does not have.
- Tests: one refusal in `Test16GuardedWrites`, two more in `Test40Hmi`, and 19 without TIA Portal
  (`HmiScreenGenerationTests`, `HmiScreenDescriptionReaderTests`, `HmiColorTests`,
  `HmiScreenComparisonTests`).

### HMI tools for classic WinCC — 2026-10-14

Same branch, `work/project-device-block-tools`, not committed. Builds with 0 warnings; **no test has
been run yet**, by the user's choice: the whole suite runs once at the end. Ninety-five tools.

- **Read:** `GetHmiInfo` lists a panel's screens, templates, HMI tag tables (with tag counts) and
  text lists by full path. `ExportHmi` writes all of it, graphic lists too, as XML into a new or
  empty directory, folders mirrored; items that fail are listed and the rest still written. The
  export is the only way to see what is on a screen: classic WinCC has no object model for screen
  items. `HmiExporter` refuses a file name two items would share instead of overwriting it.
- **Write, all through `GuardedTool.Run`:** `ImportHmiScreen` (into a screen folder, or the root),
  `ImportHmiTagTable` and `ImportHmiTextList`. Each replaces an item of the same name, so each
  exports the **whole panel** to the backup registry first and writes nothing when that export is
  incomplete.
- **`GenerateHmiTags`:** every memory tag (`%M`) of a PLC program gets an HMI tag of the same name,
  1 s acquisition cycle, through `HMI_Connection_1` unless told otherwise — how the teacher's tables
  are built (`Marxa` → `Marxa`). A tag already in another HMI table is left out, so a second run
  changes nothing. **Importing replaces a table whole**, so a target table holding any tag the
  generator would not write again (the teacher's `Tag_ScreenNumber`, say) is refused with the tags
  named. The XML builder and the selection are pure code in `TiaMcpServer.Portable/Hmi/`, tested in
  `TiaMcpServer.Spec.Test` against the table measured to compile on 2026-10-13. The generated file is
  kept in the backup's `generated` folder.
- **`CompileSoftware` compiles an HMI target too**, since it is the only check of imported or
  generated items. The switch over the software kind fails closed on anything else.
- **Not measured, and the first thing to check:** `Test40Hmi` adds the class panel with the type
  identifier `OrderNumber:6AV2 124-0JC01-0AX0/17.0.0.0` (firmware assumed) and addresses its HMI
  target by the device's bare name. Also unmeasured: how TIA Portal reports a link to a tag that does
  not exist, at import or at compile — the descriptions say only that compiling is the check.
- Tests: four refusals in `Test16GuardedWrites`; `Test40Hmi` (9, needs TIA Portal); nine in
  `HmiTagTableDocumentTests` and `HmiTagSelectionTests` (no TIA Portal needed).

### Create a project, add a device, delete a block — 2026-10-14

Branch `work/project-device-block-tools`, not committed. Closes two gaps the hopper exercise found:
the MCP could not start a project from nothing, and could not remove a block.

- **Three new MCP tools, all through `GuardedTool.Run`.** 86 tools become 89.
  - `CreateProject(targetDirectory, projectName)` — target `project`. **Refused while a project is
    open**: `Portal.CreateProject` closes the open one without saving, which the test bench relies on
    and an MCP caller with unsaved work must never get. The check is in the tool, after the guard,
    so the policy is still asked first. The portal layer now also refuses a project folder that
    already exists, with its path, instead of passing on whatever Openness says.
  - `AddDevice(typeIdentifier, deviceName)` — target the device name. A name another device already
    has is refused before Openness is called. Nothing existing changes, so no backup is taken.
  - `DeleteBlock(softwarePath, blockPath)` — target `software/blockPath`, so a policy can allow
    deleting in one group and not another. **A name pattern is refused**: `FindBlock` returns the
    first block a pattern matches, which is fine for reading and wrong for deleting. The program's
    blocks and types go to the backup registry first through `ProgramBackup`, and an incomplete
    backup deletes nothing. Lives in its own file, `PortalBlockDeletion.cs`, because
    `PortalBlocks.cs` is already over 300 lines.
- **Tests, written and not yet run:** three refusals in `Test16GuardedWrites`; `Test39CreateAndDelete`
  covers the delete and its backup, the pattern refusal, a missing block, a duplicate device name,
  an existing project folder, `CreateProject` refused while a project is open, and `CreateProject`
  through the tool with nothing open. They need TIA Portal.
- `README.md` and `src/TiaMcpServer/README.md` list the new tools; `ROADMAP.md` B1 and B2 say where
  they are.
- **Used on the real hopper project (2026-10-14)**, through the branch's Debug build driven over stdio
  with the 0.0.19 policy: `DeleteBlock` removed the six superseded blocks (`GRAFCET_INIT`,
  `GRAFCET_OUTPUTS`, `G_A6`, `G_GEMMA`, `G_PROD`, `G_SEL`), each backed up first; `Main` got Catalan
  network titles through `.s7res`; the program compiles with 0 errors and 0 warnings and was saved.

### Edges in the LAD generator, and HMI screens measured — 2026-10-13

Branch `work/lad-edges`, merged as PR #43.

- **Edges are generated.** `grafcetToLad` writes `↑A` / `↓A` as
  `P_Contact( operand := "A", bit := "A_FP1" )` / `N_Contact(...)`, one memory bit per edge
  (`A_FP1`, `A_FP2`, `A_FN1`), and the CLI lists those bits as Bool tags to create. Literals every
  branch of an OR shares now stand in series in front of it, so `X10.↑MARXA.(X21+X22+X23)` holds
  one P contact, not three. An edge that could only be copied into several branches,
  `(↑A + B).(C + D)`, is refused. **Measured in TIA Portal:** the generated block for
  `↑EDGE_IN.(EDGE_A + EDGE_B + EDGE_C)` and `↓EDGE_IN`, imported as a document into a copy of
  the hopper project (`C:/Users/mamem/tools/probe_tolva`) with its eight tags created first,
  compiled with 0 errors and 0 warnings. The copy was closed without saving.
- **`/code-review high` found ten points; eight are fixed**, each with a test that fails when the
  fix is removed: edge bits never reuse a name the chart already uses; every edge bit is set to its
  operand on the first scan, so an input already true at start-up is not an edge (measured: the
  generated `GRAFCET_INIT` compiles with 0 errors); a branch absorbed by another, `A + A.B`, is
  written as `A` instead of an empty branch; `/↑A` is refused with a reason about edges; the reader
  takes the edge contact's arguments by name, in either order; shared edge bits and coils on an edge
  bit are found across every block (`edgeBitCheck.ts`), not one document at a time; the CLI no
  longer allocates the bits twice (`generateLad`); and the three files are CRLF again.
- **Decided by the user: warn and refuse.** One edge clearing two consecutive transitions in one
  scan. With `0 -> 1 : ↑A` and `1 -> 2 : ↑A`, the second network sees X1 already set and its own
  bit still old, so the sequence jumps 0 -> 2. The set/reset method taught in class evaluates and
  fires each transition in the same network, which is where the cascade comes from; the remedy that
  covers it and level cascades too is to evaluate every transition first and fire them afterwards,
  which departs from the class layout. A pulse bit per edge, the reviewer's other proposal, does not
  stop the cascade on its own. The user chose to keep the class method: the checker reports it as
  `edge-cascade` and the generator refuses such a chart, both through `findEdgeCascadePairs`.
- **The LAD reader reads P and N contacts** as edges, and reports an error when two edge contacts
  share a memory bit — the class bug of 2026-10-08, which compiles without a word.
- Tests: 292/292 in `harness`; removing the series factoring or the shared-bit check makes the
  matching test fail.
- **HMI, measured on the class projects** (`0967 hmi_prova1`, and the teacher's
  `0967 - explicació clase` extracted to `C:/Users/mamem/tools/hmi-study/`): the panel is
  `6AV2 124-0JC01-0AX0` on classic WinCC (`HmiTarget`), not Unified. Classic HMI in Openness V20 has
  **no object model for screen items**; screens, templates, HMI tag tables, text and graphic lists,
  pop-ups, global elements, the screen overview and cycles all export to XML. Items link to tags,
  screens and functions **by name** (`TargetID="@OpenLink"`), and an HMI tag points at its PLC tag by
  name too (`Connection HMI_Connection_1`, `ControllerTag sm1`). `HmiTarget.Connections` is empty
  even so: the integrated connection is not in that collection.
- **A hand-written screen imports and compiles.** A screen with only a few attributes — one button
  running `SetBitWhileKeyPressed` on `Marxa`, one circle turning red/green on `KM1` through a
  `RangeAppearanceAnimation` — imported with `ScreenFolder.Screens.Import(..., Override)` into a
  copy of the teacher's project, and the HMI compiled with 0 errors and 0 warnings. The copy was
  closed without saving. Omitted attributes take their defaults.
- **HMI tags for PLC memory bits can be generated.** A new HMI tag table holding only, per tag, a
  name, `AcquisitionCycle`, `Connection HMI_Connection_1` and `ControllerTag` (`Gen_Marxa` →
  `Marxa`, `Gen_KM1` → `KM1`), and a screen using those tags, imported into the teacher's copy
  and compiled with 0 errors and 0 warnings. TIA Portal takes the data type from the PLC tag.
- The probe is `scratchpad/hmiprobe` of the 2026-10-13 session, not in the repository: modes
  `export-hmi`, `import-hmi` and `import-plc`, each opening a copy in a TIA Portal with no user
  interface and closing it without saving.
- Every new build of a probe executable re-triggers TIA Portal's Openness permission prompt; it
  times out with `EngineeringSecurityException` when nobody answers it.

### Gaps found on a real class exercise — 2026-10-08

Server 0.0.19 is built and unpacked in `C:\Users\mamem\tools\tia-station-mcp-0.0.19\`, not yet
registered in Claude Code (0.0.18 still is). The test case is the 0968 GEMMA exercise (rotating
conveyor with hopper, three destination belts, modes A1 F1 A2 D1 A5 A6 F4). Working through it found:

- **The MCP cannot start a project from nothing.** `PortalProject.CreateProject` and
  `PortalDevices.AddDevice` exist in the portal layer but no MCP tool exposes them; only
  `Test15MinimalFixture` calls them. To do: `CreateProject` and `AddDevice` tools through
  `GuardedTool.Run`, with their refusal tests in `Test16GuardedWrites`.
- **The `grafcet` skill must draw the GEMMA guide.** An exercise like this is GEMMA first and
  GRAFCET second, and the skill has no notion of GEMMA states. To do: a GEMMA model (the A/F/D
  states, which are used, the evolutions between them with their conditions, each state's signalling
  and the master-GRAFCET step that represents it), checked (every used state reachable, D1 reachable
  from every state, a way back to A1) and drawn in the standard layout.
- **The `grafcet` drawing overlaps labels** when a step has several outgoing transitions: on the
  master chart the `SE` condition was printed on top of `AU·↑MARXA·…`, and wide charts were cut on
  the right. Side branches ending in a jump (a "renvoi") draw cleanly and should be the layout.
- **The program was built and compiles: 0 errors, 0 warnings** (72 tags, 8 LAD blocks, saved). The
  generator's output needed four hand additions, each now measured in SIMATIC SD on a copy of the
  project and worth teaching the generator:
  - edges: `P_Contact( operand := "MARXA", bit := "MARXA_FP1" )`, and `N_Contact` alike; the
    positional form is refused ("Pin 'bit' connection is missing");
  - timers: one global DB with `T32 : IEC_TIMER;` members, called as `"Temporitzadors".T32.TON(…)`;
    a single-instance DB cannot be written as a document (`DATA_BLOCK "T_DB" : IEC_TIMER`, `: TON`
    and `: TON_TIME` all fail with "Dependent object … not found in the Project");
  - calls from Main: `"G_GEMMA"()` on its own rung, in an `ORGANIZATION_BLOCK "Main"` document;
  - **a real generator bug**: a condition with an edge AND an OR, `X10·↑MARXA·(X21+X22+X23)`, is
    expanded into three parallel branches that each repeat the edge contact on one memory bit, and
    three P contacts on one bit see a single edge between them. The edge must stay in series.
  - The checker reading LAD back skips `P_Contact`, `N_Contact` and DB-member TON calls as
    "unsupported", so it analyses those transitions without their edge or timer.
- **Network titles and comments in SIMATIC SD** (measured by importing SimaticML with a title and
  exporting it as a document): the block or network attributes carry an id —
  `S7_BlockComment := "MLC_1"`, `S7_NetworkTitle := "MLC_3"`, `S7_NetworkComment := "MLC_2"` — and
  the text sits under that id in the `.s7res` beside it (YAML: `MultiLingualTexts:` /
  `- id: MLC_3` / `en-US: …`). Imported this way, every network of the class project got a Catalan
  title. Block names with spaces and accents (`"SORTIDES ACTIVACIÓ"`) import from an ASCII file name.
- **Class layout is one block per GEMMA state** (`0_GEMMA`, `1_F1`, `2_A2`, … , `INICIALITZACIÓ`,
  `SORTIDES ACTIVACIÓ`), not one block per connected sequence as the generator writes. The generator
  should learn the grouping: each state's block holds its own sequence and the master transitions
  leaving it.
- **2026-10-15: passed on the S7-1200 itself.** After the program was moved to the teacher's style
  (lamps as memory) and given motor interlocks, the user ran 14 test cases by hand in classic
  S7-PLCSIM V20 with two SIM tables (inputs; GEMMA steps, lamps, motors): all passed. The scan
  simulator and the guide walk had agreed first. Not yet automated: ROADMAP E1/E2 still stand.
- **The MCP cannot delete a block.** After the regrouping the six superseded blocks stayed in the
  project, uncalled, until removed by hand in TIA Portal.
- **Tested end to end in PLCSIM Advanced on an S7-1500 stand-in** (a retrieved copy of TestProject1
  in `C:\Users\mamem\tools\tolva1500`, same 72 tags and blocks): 13 test cases driven through
  `WriteSimulationTag`/`ReadSimulationTags` with real timer waits. One design fault found and fixed
  in the class project (a stop during rotation left conveyor 0 between positions). An S7-1500 needs
  the TON's time type written out — `{ S7_Templates := "time_type := Time" }` on the line before the
  call, measured by importing SimaticML and exporting the document; without it, "Please select a data
  type". An S7-1200 compiles without it.
- **PLCSIM Advanced cannot run an S7-1200.** Measured: `CreateSimulationInstance` with `CPU1214C`
  lists only S7-1500, ET 200SP and ET 200pro types. Class projects are S7-1200, so the MCP cannot
  test them in simulation until it drives the classic S7-PLCSIM V20 (gRPC, undocumented).
- **The `grafcet` checker cannot express forcing orders** (`F/G_PROD:{30}` on the emergency step),
  so a hierarchical GEMMA design cannot be checked whole; and its `transient-evolution` rule warns on
  any negation that already held when the step activated (11 false positives on this exercise).

### The web platform, phase 4, step 3: the control room screens — 2026-10-06

Merged as PR #41 (2026-10-08). Step 2 (the workspace endpoints) was merged as PR #40.

CI's dashboard job failed on the first push: the control room imports types from `platform/src/`,
and those import drizzle-orm, pg and better-auth, which `tsc` resolves from `platform/node_modules`
— present on a developer's machine, absent on a fresh runner. The job now runs `npm ci` in
`platform/` too. Reproduced locally by moving that folder aside: the same 51 errors.

A **Control room** view in the dashboard, beside the harness views, over the step 2 endpoints. All
in `dashboard/src/controlRoom/` and `views/ControlRoomView.tsx`:

- **Routing.** A view now owns everything below its fragment (`viewFromHash`), so
  `#/control-room/projects/12/changes` is a link somebody can send. `controlRoomRoute.ts` reads and
  writes those places; an unknown section opens the summary, an id beyond the integer range the
  workspace. `useHash` replaced App's private hook.
- **Signed out** is told to sign in; the platform not running is said as such; **no organisation
  yet** is offered creating one (Better Auth's `organization.create` through `organizationClient`,
  slug from the name plus six random characters).
- **Sidebar**: organisation chooser, search over loaded projects (name or station), the folder tree
  with each project's LED and word (`StatusLooks`, a record over `ProjectStatus` so a fifth status
  does not compile). Folders are created, renamed, moved (a select that never offers the folder or
  anything inside it) and deleted (asked again in place, saying projects go to the top level).
  `buildTree` leaves nothing out: a folder with a missing parent or caught in a loop is drawn at the
  top, once; a project in an unknown folder is unfiled.
- **Project page**: header, tabs with counts, and *Summary* (status tiles, author and confirmed
  person, changes by outcome, where it is filed and moving it), *Changes* (outcome filter, paged
  with `before`, the shared `OutcomeBadge` now also used by the audit view) and *Compilations* (each
  opens to its messages). The rack, description and AI button of the design are **not** drawn: no
  data is behind them yet.
- **Workspace home**: projects by status, linking a station with its pairing code (admin only), and
  creating another organisation.
- An open project's organisation wins over the one picked last (`chooseOrganization`), so a sent
  link shows that project's folders; picking an organisation leaves the project.
- Buttons are hidden by role (`roleActions.ts`, mirrored from `permissions.ts` because the bundle
  must not import server code); the server still decides every request.
- `send` in `api.ts` for changes: always JSON from the page's origin, the server's reason thrown.
- The header and footer no longer claim the page changes nothing: it changes the platform's own
  record, never TIA Portal or a controller.

**Verified**: dashboard type-check and production build, exit code 0. The build's 500 kB chunk
warning was already there on `main` (654 kB there, 694 kB here). Dashboard tests 36/36, 24 new.
Mutations, each caught: the `/` in `viewFromHash`, the loop guard in `buildTree`, the excluded subtree
in `folderChoices`, a case-insensitive role. A fifth survived because the code was redundant (a
missing parent was already handled by the stranded-folder pass); removed.

**In a browser, signed in with Google, against the development database**: a wrong pairing code
refused with the server's sentence and the form kept; the real code, typed in lower case without the
dash, **linked `MANUELA` to organisation `0967`** (it stays linked). Then, over a demo project inserted
by hand and deleted afterwards: the LED and word in the sidebar, creating a folder, filing the project
in it, the summary, the changes with the outcome filter, the compilations opening to their messages,
and deleting the folder (asked in place; the project returned to the top level). Console clean.

Two things the browser found, both fixed: **a refresh unmounted the form that caused it**, so the
"linked" sentence never showed (`useKeptWhileReloading` keeps the last workspace on screen while it
is read again — never a failed read); and the four folder buttons cut names to "0965 Sistemes …"
(now shown only on hover or keyboard focus — this last change not yet seen in the browser).

**Why there were no real projects**: the installed server is 0.0.18 and writes only `audit.jsonl`
(its 264 changes are imported, all unfiled); `projects.jsonl` and `compilations.jsonl` came with web
phase 2. A real project appears once a newer server has opened one and `npm run import` has run.

**`npm run db:studio`** in `platform/` opens Drizzle Studio on the development database.
`drizzle.config.ts` now reads `../.env` itself (drizzle-kit does not take `--env-file`) and passes
`DATABASE_URL` as its credentials when there is one. Bound to `127.0.0.1`: drizzle-kit's default is
`0.0.0.0`, which would serve the database to the network. The page is `https://local.drizzle.studio`,
Drizzle's own site, talking to the local process; the data does not leave the machine. Seen listening
on 127.0.0.1:4983.

**Code review** (`/code-review high`) found ten things; nine fixed, one measured and left:

1. Filing kept a deleted folder selected → the form is keyed by where the project is now.
2. Compilations silently cut at 50 → asks the platform's limit (100) and says "Showing the 100
   newest of 120 compilations" (`describeShown`). The platform has no paging for compilations yet.
3. Filing offered the sidebar organisation's folders and role → the project's own role, and no
   folders unless the project is in the sidebar's organisation.
4. Leaving a project opened from a link jumped to the first organisation → opening a project makes
   its organisation the choice (only when the open project changes, or picking another organisation
   would be undone in between).
5. Folder buttons unreachable on touch → hidden until hover only where the pointer can hover.
6. Creating an organisation said nothing → says so and opens it (`choose` in the context).
7. The active "Control room" tab did not return to the workspace → each tab sets the hash on click.
8. Three copies of the LED and word → `StatusLed` with a `className`.
9. `groupBy` copied arrays; the tree was rebuilt every render → pushes, and the whole tree is
   memoised in `Room`.
10. `.env` relative to the working directory → **left**: drizzle-kit resolves `schema` and `out` the
    same way (run from the repository root it finds no schema, measured), so the config only works
    from `platform/` whatever this path is. Said in the config.

Seen in the browser after the fixes: 6, 4 (Back stayed in `0967`), 1, 5 (on a desktop) and 7; then the
demo project and a demo organisation were deleted from the development database. Dashboard tests
38/38; the new `describeShown` rule removed fails its test. Type-checks of both packages clean.

Still not seen in a browser: the folder buttons shown only on hover or keyboard focus.

**Next**: phase 4's done-criterion: the teacher signs in from another
machine and reads a project — which needs the server reachable from there (open question in
`docs/WEB-PLATFORM.md`).

---

### The web platform, phase 4, step 2: the workspace behind the screens — 2026-10-04

Merged as PR #40.

- **Who sees what.** A station belongs to one organisation (`station.organization_id`), and its
  projects are seen by that organisation's members, as their role allows; a station nobody linked
  is seen by nobody.
- **Linking takes a pairing code issued on the station's own machine** (`npm run pair -- --station
  MANUELA`): eight characters with no 0/O or 1/I/L, single use, 30 minutes, stored as its SHA-256.
  The code review found the first version let **any signed-in person take any unlinked station**:
  anybody can create an organisation and be its admin, and the admin role was all linking asked for.
  Holding a code only the station could print is the proof now. One conditional UPDATE decides it
  (name, code, expiry, unlinked or already this organisation's), so two admins cannot both win and a
  linked station is never taken; every failure gives the same answer, so nobody can list stations.
- **Folders** (`folder`, nested, per organisation) and `project.folder_id`; migrations `0004` and
  `0005` (pairing). Creating, renaming, moving and deleting folders and filing projects take
  `project:describe` (engineer and above). Every folder write runs in a transaction holding an
  advisory lock per organisation, so two concurrent moves cannot loop the tree; folders nest at most
  32 deep, and a walk that reaches the limit refuses (the first version stopped walking and allowed
  the move — the bound failed open). A project cannot be filed in another organisation's folder;
  deleting a folder returns its projects to the top level.
- **`src/workspace/`**: `readWorkspace` (organisations, folders, projects with a status from their
  latest compilation: ok, warning, error, unknown), `readProject` (with the confirmed author and
  changes by outcome; its independent queries run together), `listChanges` (by outcome, paged with
  `before`), `listCompilations` (with messages, undated ones last as in the status), the folder
  operations, `issuePairingCode` and `linkStation`. Refusals are results — `invalid`, `not-found`,
  `forbidden` — and **a project somebody may not read is "not found"**, so a stranger does not learn
  it exists. A TIA identity can now only be claimed on a station of the claim's organisation.
- **The server** has a route table (`server/router.ts`, `routes/peopleRoutes.ts`,
  `routes/workspaceRoutes.ts`), and everything of the platform's own is under `/api/platform/`; the
  dashboard proxies `/api/auth` and `/api/platform` and nothing else. Client mistakes are 400s, not
  500s: a body that is not a JSON object, a folder id that is neither a number nor null, a path
  parameter that does not decode; an id beyond PostgreSQL's integer range is a 404. An empty PATCH
  returns the folder unchanged. A DELETE must come from the web's origin too.

**A second review round** found no security issue, and ten of robustness and form, all fixed: a
profile field that is not text, a body folder id beyond the integer range and an unreadable paging
cursor are 400s (`server/requestFields.ts` reads every body field and query number; `BadRequest`
has its own file); a folder move checks its subtree's height against the depth limit, not only
loops; the project page reuses the row its access check read; the workspace is four queries however
many organisations; `station.organization_id` and `project.folder_id` are indexed (migration
`0006`); the default page size is named.

**Verified**: platform 87/87. Mutations, each caught by its own test: a stranger told "forbidden";
the folder loop check removed; the pairing code, its expiry, its single use and the "not another
organisation's" condition each removed; a folder of another organisation accepted; a text folder id
read as the top level; an identity claimed on another organisation's station; a non-object body
let through; a move's subtree height ignored; the batched workspace not filtered by organisation; a
profile read without checking types. The development database applied `0004` to `0006`.

**Next**: the screens — the control-room sidebar and project page in the dashboard, over these
endpoints, beside the harness views; creating an organisation and pairing `MANUELA` from the web.

---

### The web platform, phase 4, step 1: every change records its project — 2026-10-04

On `work/platform-web`, uncommitted. The user chose the "control room" design (artifact
https://claude.ai/artifact/2mm4NEgmLHVdp1faUP78L2, boards prefixed "Sala de control") and that the
web platform lives beside the harness dashboard rather than replacing it.

**Why this came first**: the audit trail did not say which project a change was made in. The target
is a path inside a project (`PLC_1/Blocks/FC_Motor`), and opening a project is a read, so it is not
audited — measured on the installation's real trail: no `OpenProject` entry in 264. Inferring the
project from the last one opened would misfile changes whenever the server attaches to a project
somebody opened by hand. So the trail records it:

- **Audit chain version 3** adds `project`, inside the hash. `ChangeRequest.WithProject`, carried to
  `ChangePlan` and `AuditEntry`; `JsonlAuditTrail` writes `"v":"3"`, and v1 and v2 lines keep
  verifying with their own field lists.
- **`GuardedWrite` stamps it**, through a new `IProjectContext` (Portable), before the policy decides,
  so refusals carry it too; and **`Confirm` refuses a plan when the project open then is not the one
  it was proposed in** (Workshop Mode), recorded like a mode mismatch. `GuardedWrite` now takes six
  collaborators; its remark says why that stays.
- **The project path is remembered, not read from TIA Portal when asked.** `Portal._project` became
  the private property `CurrentProject`, whose setter keeps `OpenProjectPath` (77 uses across ten
  files renamed; the compiler checked them). `PortalProjectContext` reads that string, so a write
  that does not hold the Openness gate — the simulation tools — never touches TIA Portal for it, and
  a TIA Portal failure cannot turn a refusal into an operation failure. The fallback guard reaches
  the portal through `PortalForBookkeeping`, which skips the gate check because it only reads memory.
- **The contract is a golden trail written by the C# code**: `AuditTrailContractTests` asserts the
  server writes `harness/test/assets/audit-chain-golden-v3.jsonl` byte for byte (on a mismatch it
  leaves the actual output in a per-run temporary file and names it), and the harness verifies the
  same file. The harness verifier and reader learned version 3.
- **The platform** stores `change.project_path` as recorded and `change.project_id` when there is
  one (migration `0003`, `ON DELETE SET NULL`); a change with no project stays unfiled, never guessed.
- **`Test16GuardedWrites` was broken on `main` since PR #34**: 34 tests expected the old refusal text
  "no policy is configured", which batch 2 replaced with "no policy file was found at …". Nobody had
  run it since. Updated to the current text.

**Code review** (`/code-review high`) found ten things; all fixed. The serious ones: the first
version read the project from TIA Portal on every write, outside the Openness gate for the
simulation tools, and broke the fallback guard; a Workshop plan could be confirmed in another
project; and a TIA failure while reading the project would have become an unrecorded failure.

**Verified**: Governance 245/245 (new: the project on every line and on a refusal; a confirmation in
another project refused, and one differing only in case run; v3 chain tests; the contract test).
Harness 287/287. Platform 49/49, the test database migrated from scratch; the development database
applied `0003`. With TIA Portal: `Test1`, `Test2`, `Test5`, `Test16`, `Test17`, `Test21`, `Test22` and
`Test38`, 83 passed and 3 ignored (`Test22`, no multiuser session asset — unchanged), including
`WriteScl_AllowedTarget_RecordsTheOpenProjectOnTheAuditTrail`. Mutations: the guard not stamping
the project fails both guard tests; confirm not comparing projects fails its test; the importer not
filing the project fails the v3 import test.

**Next in phase 4**: station-to-organisation link, folders, read-only endpoints for the workspace,
a project, its changes and compilations, guarded by `roleCan`; then the screens in the dashboard.

---

### The web platform, phase 3: people can sign in — 2026-10-04

**Signing in with Google works**, tried by the user in a browser: one person, one Google account,
an active session, the e-mail verified and the photo read. GitHub is configured the same way and
not yet tried. Phases 1 and 2 were merged as PR #37; this is `work/platform-auth`, uncommitted.

- **Better Auth 1.7.7** with Google and GitHub, **telemetry off**. Its seven tables were written from
  what Better Auth itself reports it needs (`getAuthTables` with the organisation plugin), not from
  memory. The schema is now split: `src/db/schema/history.ts`, `auth.ts` and `people.ts`, re-exported
  by `schema.ts`. Migration `0002`.
- **Roles in one table** (`src/auth/permissions.ts`), read by Better Auth and by the platform:
  viewer, engineer, supervisor, admin. The creator of an organisation is its admin. `roleCan`
  grants nothing to a role it does not know.
- **Profiles**: job title, specialty, company, bio, languages, certifications — all optional, each
  bounded. **TIA identities**: a member claims "I am this author on that station"; only a supervisor
  or admin of the same organisation confirms; **nobody confirms their own, an admin included**; a
  partial unique index keeps one confirmed person per author and station.
- **`npm run serve`**: 127.0.0.1:4318, Better Auth under `/api/auth/*`, plus `/api/me`,
  `/api/me/profile` and `/api/identities`. A change must be JSON from the web's own origin, against
  cross-site request forgery. The dashboard's development server forwards those paths to it, so the
  providers return to `http://localhost:5173/api/auth/callback/<provider>`.
- **Dashboard**: an account menu in the header (sign in with either provider, name and photo, sign
  out); `better-auth` client added.
- `.env` holds the six sign-in variables (the secret generated at random, never printed);
  `.env.example` documents them.
- **Dependencies at their latest stable**, asked for by the user: TypeScript 7.0.2; `@types/node`
  follows the installed Node 24 rather than the latest 26, so the compiler accepts no API the
  runtime lacks.

**Verified**: `platform` 47/47, exit code 0, eight runs in a row. Removing the own-claim rule, the
role check, the duplicate-author handling or the origin check each fails its test. The server test
uses a real Better Auth session with its cookie signed as Better Auth signs it. Dashboard: types,
12/12 and a build. **Seen once, not explained**: in one full run `projectImport.test.ts` ended
without reporting its tests, right after a mutation run; it passed alone and in the eight runs since.

**The next action**: try GitHub sign-in; commit; then phase 4 — the sidebar with folders and
projects, the project page, and the change and compilation views.

---

### The web platform: designed, not built — 2026-10-03

The database and cache asked for on 2026-09-29 grew into a web platform: projects in folders, their
change history and compilations, descriptions written by hand or by AI, engineer profiles, and
sign-in so that the teacher and colleagues can read it. **The design is `docs/WEB-PLATFORM.md`**,
on `work/web-platform-design`. The user decided: Better Auth with Google and GitHub, PostgreSQL
with Drizzle, Docker Desktop for development, the harness importing the server's files (the C#
server keeps writing `audit.jsonl` and does not talk to the database), and access for people on
other machines. Personal data stays minimal and optional.

Two findings shaped it. Compiling is in the audit trail already — `CompileSoftware` goes through
`GuardedTool` — but without its error and warning counts or messages, so the server will write a
`compilations.jsonl`. And the harness API listens on loopback on purpose, so the public server is a
new package, `platform/`, rather than an extension of it.

Docker Desktop 4.93.0 was installed with winget on 2026-10-03; the user is in `docker-users`.

**Phase 1 is done**, same day, uncommitted on the same branch:

- `docker-compose.yml` at the root: `postgres:18`, a named volume, bound to `127.0.0.1:5433`. Port
  5433 because the machine already runs a **native PostgreSQL 18 service** (`postgresql-x64-18`) on
  5432, left untouched. `platform/docker/init/` creates `tia_platform_test` when the volume is new.
  The password lives in the root `.env` (ignored), generated at random; `.env.example` is committed.
- `platform/`, a new Node package with the harness's conventions (types stripped, no build,
  `node --test`): the Drizzle schema (`station`, `change`), the first migration in `drizzle/`,
  `npm run db:migrate`, and `npm run import:audit -- --station <name> --file <audit.jsonl>`.
- `importAuditTrail` verifies the chain with the harness's own `verifyAuditChain` and judges each
  line with its `parseEntry` (now exported), so a line the workshop gate counts as unreadable is
  unreadable here too. A broken chain or an unreadable line refuses the whole trail, naming the
  line, and writes nothing. Entries are keyed by their chain hash (a hash of the line for entries
  from before chaining), which makes the import idempotent.
- `.gitignore` gains `platform/node_modules/`, which was not covered.

**Verified**: `platform` 9/9 against the test database; harness `auditTrail`, `auditChain` and `gate`
41/41 after the export. Removing the chain check fails the edited-entry test; removing
`onConflictDoNothing` fails the two idempotence tests. The installation's real trail (264 entries,
2026-09-23 to 2026-10-03) imported as station `MANUELA`: 264 new, then 0 on the second run.

**Phase 2 is written**, same day, unstaged on the same branch (phase 1 is staged and not yet
committed; committing without `-a` keeps the two apart):

- **The server writes two journals** beside the audit trail, `.tia-mcp/compilations.jsonl` and
  `.tia-mcp/projects.jsonl` (`--compilations` and `--projects` to move them).
  `JsonlJournal<T>` in a new Portable folder, `History/`: append-only, UTF-8 without a BOM, appends
  under a lock, no hash chain — it records facts, not decisions. `HistoryRecorder` writes them, and
  **a failed record never fails the tool**: the compilation already happened, so the failure comes
  back as a sentence in the tool's answer and an error in the log. `CompileSoftware` records every
  message, not only the errors; `OpenProject` and `RetrieveProject` record the project's path,
  name, author, creation and last change, read through `ProjectBase`'s typed properties
  (`GetProjectSummary`, checked by reflection on the V20 DLL). Registered by `HistoryRegistration`,
  its own class because `Program.cs` is at the size limit.
- `CompilationReport`, `CompilationMessage` and `CompilationSeverity` moved to Portable — they never
  used Openness — and the enum got its own file.
- **The contract between the two languages is a pair of golden files**, `platform/test/assets/
  compilations-golden.jsonl` and `projects-golden.jsonl`. `JournalContractTests` asserts the server
  writes them byte for byte; the platform's tests import them. It caught the first guess at once:
  the journal writes `+` in a timestamp where the audit trail writes `+`.
- The platform gains `project`, `compilation` and `compilation_message` (migration `0001`), and
  importers for both journals: all or nothing, naming the line that is not a record. Compilations
  are idempotent by a hash of their line; a project record updates its row only when it is newer,
  so the latest wins in any import order. A compilation of a project never described creates the
  project from its path. `npm run import -- --station <name> --directory <.tia-mcp>` imports the
  audit trail, then projects, then compilations, and skips a file that is not there, saying so.

**Verified**: Governance 237/237 (nine new: `JsonlJournalTests`, `HistoryRecorderTests`,
`JournalContractTests`); `platform` 19/19. Removing the newer-wins condition, the compilation
`onConflictDoNothing` or the message insert each fails its test. 0 warnings. With TIA Portal:
`Test38History` 3/3, and with `Test5McpServer` and `Test17WritesApplied`, whose tools changed,
32/32. With the compile tool made to skip the record (a mutation that still compiles; removing
the call outright leaves a private method unused, which is a build error, and the first attempt
ran stale binaries), both compilation tests fail. `AssemblyHooks` registers the journals under
the run's working root.

**The next action**: phase 3 — Better Auth with
Google and GitHub, profiles, organisations and the TIA identity claim. Still open: where the server
lives once others need it, which decides the HTTPS address the sign-in providers require.

---

### A class activity found four frictions; the first is fixed — 2026-09-30

The user did a class exercise through the installed MCP (0.0.18): a motor with an hour counter and a
start counter on an S7-1200 in LAD, project `Project1`, PLC `S7-1200 station_1/controlador_1`. It
compiled with 0 errors; the facts of TIA measured on the way are in the agent's memory. She asked
that every class activity feed the knowledge layer and the MCP's ease of use. What it found:

1. **A policy refusal did not say how to lift it.** Only "on no allow list"; the policy file of the
   installation and its syntax had to be found by hand. **Fixed**: `ModeRules` now carries the file
   it came from, and an unlisted target is refused with the file, the exact entry to add to
   `study.allow` (or, in Workshop, that a person writes it out in full, with no wildcard offered),
   and that the server reads the policy when it starts. A missing file names where it was looked for
   and the template to copy. The switch over the mode throws on an unknown one. Tests in
   `WritePolicyTests`: `Decide_UnlistedTargetInStudy_SaysWhichFileAndWhatToAdd`,
   `Decide_UnlistedTargetInWorkshop_DoesNotOfferAWildcard`, `Decide_UnlistedTargetInAnUnknownMode_Throws`,
   `Load_MissingFile_RefusalSaysWhereItLooked`. 0 warnings; **not yet run**.
2. **TIA Portal online** makes every export fail with "This function is not supported in online mode";
   the MCP passed it on instead of saying "go offline first". **Addressed, not yet measured online**:
   `RequireOfflineSoftware` (`PortalOnlineState.cs`) asks Openness for the CPU's `OnlineProvider.State`
   — the class, its `State` and the seven `OnlineState` values were checked by reflection on the V20
   DLL — and refuses with `InvalidState` and "go offline" before the ten exports, imports and
   `WriteScl` that go through it. It asks the state rather than matching the message, which is in
   TIA Portal's UI language. Reads are not checked: `GetSoftwareTree` was measured to work online.
   States other than Offline, NotReachable and Incompatible are refused with Online; only Online is
   measured. Offline behaviour is covered by the existing tests; the online refusal needs a CPU
   online, by hand in TIA Portal or through PLCSIM Advanced in `Test11Download`.
3. **No tag tools in the installed version**; the repository has `CreateTag`. Solved by installing a
   newer build, which waits on the order decided on 2026-09-27.
4. **`ImportFromDocuments` failed with no reason** on invalid syntax: fixed in the repository by PR #32,
   not yet installed.
   The same activity measured that the SD import **refuses absolute addresses** (`Contact( %I0.3 )`
   does not import) but accepts tag names that do not exist yet, so a program for new I/O always
   needs its tags created first — one more reason for the tag tools to reach the installation.
5. **TO DO, asked by the user: the MCP cannot enable the CPU's clock memory or system memory byte**
   (CPU properties, "System and clock memory"). Class exercises rely on them: `Clock_1Hz` counts
   seconds, `FirstScan` initialises. She had to tick it by hand. The installed version has no
   device-parameter tool at all; the repository's `SetDeviceParameter` (phase 7) may reach the
   attributes.
   **Measured on 2026-10-03: on an S7-1200, Openness V20 does not reach them.** On `Project1`'s CPU
   1214C DC/DC/DC (`6ES7 214-1AG40-0XB0`, firmware V4.7) `GetAttributeInfos` lists 31 attributes and
   none is the clock or system memory; asked by name, `SystemMemoryByte`, `SystemMemoryByteAddress`,
   `ClockMemoryByte` and `ClockMemoryByteAddress` each throw `EngineeringNotSupportedException`, on
   the CPU and on every item under it. The CAx (AML) export of the project carries none of them
   either. Those four names come from Siemens' own *TIA Portal Openness Hardware parameters* PDF
   (`PublicAPI\V20\HW Parameter description`), which documents them for the S7-1500 only — so
   `SetDeviceParameter` should reach them there. **Measured the same day on the test project's
   S7-1500 (`PLC_0`): it does**, and enabling `ClockMemoryByte` creates the tag `Clock_1Hz`
   (`Test37ClockMemory`; with the write removed the tag test fails, so the CPU started without it).
   Where a device does not expose them, `SetDeviceParameter` now says so and where to tick it by
   hand (CPU properties, General > System and clock memory) instead of offering near misses that
   read as a misspelling: `UnreachableParameterGuidance` in Portable, `UnreachableParameterGuidanceTests`
   (four, no TIA Portal), and the third test of `Test37ClockMemory` on an HMI runtime, which fails
   with the guidance removed. Governance 226/226; `Test30` and `Test37`, 14/14. Uncommitted, on
   `work/clock-memory-guidance`. With the setting ticked by hand,
   the tags are in `Default tag table`: `Clock_Byte` `%MB0`, `Clock_10Hz` `%M0.0` to `Clock_0.5Hz`
   `%M0.7`, and `FirstScan` `%M1.0`, `DiagStatusUpdate` `%M1.1`, `AlwaysTRUE` `%M1.2`,
   `AlwaysFALSE` `%M1.3`. The measurement was a read-only probe attached to the open TIA Portal.
   Same session, a friction of the installed 0.0.18: `GetDevices` and `GetDeviceItemInfo` answered
   "An error occurred." on `Project1`, with no reason. **Found and fixed in the repository**, on
   `work/cpu-clock-memory`: `EngineeringAttributeReader` put the raw Openness value in
   `ObjectAttribute.Value`, and some attributes hold live engineering objects. Serialised one by
   one with System.Text.Json on `Project1`, 8 of 55 failed with an object cycle: `CommentML`
   (`MultilingualText`, through `Culture.Parent`), `Container` and `Items` (through
   `Container.DeviceItems`). The SDK writes the answer after the tool returns, outside its catch,
   hence no reason. `AttributeValueDetacher` (Portable) keeps plain values and arrays of them and
   turns anything else into its text; the reader applies it, so `GetDevices`, `GetDeviceInfo`,
   `GetDeviceItemInfo`, `GetBlockInfo` and `GetTypeInfo` are all covered. `SetDeviceParameter`
   still parses against the raw value, so its refusals do not change. Tests:
   `AttributeValueDetacherTests` (six, no TIA Portal) and, in `Test5McpServer`,
   `GetDevices_ProjectOpen_AnswerCanBeWrittenAsJson` and `GetDeviceItemInfo_ThePlc_AnswerCanBeWrittenAsJson`,
   which serialise with `McpJsonUtilities.DefaultOptions` — the existing tests called the tools
   but never wrote their answers. 0 warnings. **Verified on 2026-10-03**: Governance 219/219;
   `Test3Devices`, `Test5McpServer` and `Test30Parameters`, 52/52. With the detach removed from the
   reader, both JSON tests fail.

On the same branch as the bulk exports below, `work/batch2-bulk-exports`, since both are uncommitted.

---

### Batch 2, last item: the bulk exports name what they could not write — 2026-09-30

**`ExportBlocks` and `ExportTypes` return an `ExportReport<T>`** with the items exported and the
failures, and the tools carry them in `Failed`, with `failedBlocks`/`failedTypes` in `Meta`, a
sentence in the message and `success` false when there are any. They used to answer success and
leave the failures in the log. `ExportReport<T>` replaces `DocumentExportReport`, so the three bulk
exports share one report. The two loops, over a hundred lines each with four catch blocks, are one
`TryExportXml` in `PortalXmlExport.cs`.

**The single `ExportAsDocuments` throws with the reason** instead of answering false, and goes
through the bulk export's per-block routine. With `preservePath` it now mirrors the block's group
the way every other export does, rather than the path the caller typed. The three copies of the V20
check are one `RequireDocumentSupport`.

**`ExportBlock` and `ExportType` resolve the software path first**, so an unknown one is "PLC
software not found" instead of "Block not found".

**The three bulk exports report progress per item and can be cancelled**, both of which
`CLAUDE.md` asks of a long operation and the 2026-09-27 entry left for this batch. The portal
methods take a `BulkExportRequest` (path, directory, filter, `preservePath`), an `IProgress<int>`
told after each selected item, the inconsistent ones included so the count reaches the total the
tool announced, and a `CancellationToken` checked before each item. The tools take the token the
MCP SDK passes, carry it in `BulkCall`, and turn the counts into notifications through
`ProgressReporter.PerItem`, an `ItemProgress` that sends them in order — `Progress<T>` would post
them to the thread pool. A cancelled call is let through as a cancellation; the tools' catch-all
used to turn every exception into an internal error.

**Tests**: `Test5McpServer` gains `ExportBlocks_` and `ExportTypes_AFileThatCannotBeWritten_IsNamedInFailed`
(the target file held open with no sharing); `Test4Software` gains `ExportBlock_` and
`ExportType_UnknownSoftwarePath_ThrowsNotFoundNamingTheSoftware`; `Test33DocumentExport` gains
`ExportAsDocuments_ABlockThatDoesNotCompile_WritesItsDocument` and `_ABlockThatDoesNotExist_ThrowsNotFound`.
`Test4Software` also gains `ExportBlocks_WithAProgressSink_CountsEveryBlockInOrder` and
`ExportBlocks_CancelledBeforeStarting_ThrowsAndWritesNothing`; `Test5McpServer`,
`ExportBlocks_CancelledCall_IsNotReportedAsAFailure`.
It compiles with 0 warnings. **Not yet run against TIA Portal**: the user had TIA Portal open, and
the round of tests is planned for after the next piece of work.

**Uncommitted, on `work/batch2-bulk-exports`**, cut from `main` after PR #33. Several files show as
staged; that was not done in this session.

**Verified on 2026-09-30**, with the offline check and the policy guidance of the entry above in
place: Governance 213/213, Spec 44/44, OpcUa 33/33; `Test4`, `Test5`, `Test9`, `Test33`, `Test35` and
`Test36`, 83/83. Each change was removed and its tests run: without the `Failed` entry in
`TryExportXml`, both locked-file tests fail; without `progress?.Report`, the progress test; without the
tool's cancellation filter and the portal's `ThrowIfCancellationRequested`, the two cancellation
tests; without the file in a policy refusal, the Study test, and without the missing-file branch, the
missing-file test. No other test failed in any round. The first governance mutants did not compile —
an unused private member is a build error here — so subtler ones were used.

**The next action.** Batch 2 is done: this branch is ready for its pull request. The online refusal
itself still needs a CPU online to be measured. After it: the
database and cache the user asked for (see the entry below).

---

### Batch 2, fourth item: the imports throw with a reason, and every program write takes a full backup — 2026-09-30

**`ImportBlock` and `ImportType` no longer answer `false`.** A file or a group that does not exist is
`NotFound`, XML TIA Portal rejects is `WriteFailed`, and the tools report through `ToolFailure`.

**A real safety hole, found while adding the backup the imports were missing.** `CLAUDE.md` says
every write is preceded by an export of the previous state. The four imports took none, and
`WriteScl` took one with the bulk SimaticML export, which skips a block that does not compile and
only logs what it could not write. In the generate, compile, fix loop the block about to be
overwritten is the one that does not compile: the backup left out the one copy that mattered, and
the write went ahead.

**`ProgramBackup`** exports every block and type of the program, mirroring the groups: SimaticML for
what compiles, SIMATIC SD documents for what does not. If a single item cannot be saved, the write is
refused with `WriteFailed`, naming each item and TIA Portal's reason, and nothing is written.
`WriteScl`, `ImportBlock`, `ImportType`, `ImportFromDocuments` and `ImportBlocksFromDocuments` all go
through it; the four import tools now allocate a directory in the backup registry and declare it in
the plan, as `WriteScl` does. The document imports take a `DocumentImportRequest`, since the bulk one
would otherwise have had six parameters.

**Two facts measured on the way (2026-09-30).**
- The `DirectoryInfo` that `Directory.CreateDirectory` returns keeps only the last folder name as its
  original path on .NET Framework, and `ExportAsDocuments` reads that and refuses it: "The argument
  'directoryInfo' cannot be a relative path". Pass `new DirectoryInfo(path)`.
- In the test project, SIMATIC SD export refuses `Main` ("mixed programming languages") and the other
  OBs and `FC_Block_1` ("project modifications made with a TIA Portal version earlier than V20 Update
  4", which needs the SimaticSdEnabler add-in, SIOS 109994073). So a program holding one of those
  **and** not compiling cannot be backed up, and a write to it is refused. That is the rule working,
  not a defect; the message says why.

**Tests**: `Test4Software` gains `ImportBlock_FileThatDoesNotExist_`, `_GroupThatDoesNotExist_`
(`NotFound`), `_FileThatIsNotSimaticMl_ThrowsWriteFailed` and `ImportType_FileThatDoesNotExist_`;
new `Test36ProgramBackup`: a block that does not compile is in the backup as a document; a backup
that cannot be written refuses `WriteScl` and the block does not exist afterwards; `ImportBlock`
keeps the block it replaces. **Verified on 2026-09-30**: 0 warnings; `Test4`, `Test9`, `Test16`,
`Test31`, `Test33`, `Test35` and `Test36`, 98/98. With `ImportBlock`'s catch swallowing again, its
three tests fail and no other. With `WriteScl` back on the old backup, both `WriteScl` tests of
`Test36` fail: it skipped the broken block, **and it wrote although the backup failed**.

**Uncommitted, on `work/batch2-imports-and-exports`**, cut from `main` after PR #32.

**The next action.** The rest of batch 2: `PortalBlocks.ExportBlocks` and `PortalTypes.ExportTypes`
(per-block failures only logged), the single `ExportAsDocuments` (`false` for a block it did not
find), and `ExportBlock` saying "Block not found" for an unknown software path. Then the database
and cache the user asked for on 2026-09-29, to show the latest states and changes: PostgreSQL with
Drizzle on the TypeScript side, fed from `audit.jsonl` and the backup registry — to be designed with
her first.

---

### Batch 2, second item: the export tool's empty catch, and a device filter that was skipped — 2026-09-29

**`McpServer.ExportBlock` went from 97 lines to 30**, with the suggestion for a bare name in its own
`SuggestBlockPaths`. The empty catch around that suggestion is now a logged warning: the suggestion
is advice on top of "not found", so a failure to build it must not replace the answer, but it no
longer vanishes. It is the one catch in this batch that deliberately does not rethrow, like
`ProgressReporter`'s. Other failures go through `ToolFailure`; an `ExportFailed` still carries TIA
Portal's own reason.

**The commented-out code in `PortalDevices.FindDevices` was hiding a defect.** The devices at the
top of the project were added without the name filter, so `GetDevices("^PLC_1$")` also answered
every device outside a group, and an invalid filter passed unnoticed in a project with no groups.
The filter is now parsed before the walk and applied to them too. The commented block, which would
not have compiled, is gone. **Still open**: devices under `UngroupedDevicesGroup` are not listed by
`GetDevices` although `GetProjectTree` shows them. The test project has none, so it is not measured;
deciding it needs a project that does.

**Tests**: `Test3Devices` gains `GetDevices_FilterOnATopLevelDevice_ReturnsOnlyThatDevice` and
`GetDevices_InvalidFilter_ThrowsInvalidParams`; `Test5McpServer` gains
`ExportBlock_ExistingPath_ReportsSuccess` and `ExportBlock_BareName_ThrowsInvalidParamsSuggestingTheFullPath`.
It compiles with 0 warnings.

**Verified on 2026-09-29, the whole suite**: `TiaMcpServer.Test` 294 passed, 4 skipped (the download
and the three session tests, skipped as before), 0 failed, in 22 minutes; Governance 209/209, Spec
44/44, OpcUa 33/33. With the filter fix removed, `Test3Devices` fails
`GetDevices_FilterOnATopLevelDevice_ReturnsOnlyThatDevice` and nothing else, answering
`S7-1500/ET200MP-Station_3, PC-System_0, HMI_0` for `^HMI_0$`. The invalid-filter test passes
without the fix too, because the test project has groups; it guards the new early parse. The
`ExportBlock` tests guard behaviour the rewrite had to keep, not a defect: the empty catch never
fired in them.

**The log-only catches, read before touching them**: the two in `Portal.cs` are in `Dispose` and
`ReleaseProjectIfOwned`, where logging is right — a release must not throw. The ones in
`FindBlocks` and `FindTypes` are not, and next to them is a worse case: an unknown `softwarePath`
answers an empty list, "no blocks", instead of `NotFound`.

### Batch 2, third item: the finders stop answering "no blocks" for a path that does not exist — 2026-09-29

**`FindBlocks`, `FindTypes` and `GetBlockHierarchy` go through `RequireSoftware`**, the lookup the
tag tables already used: no project open is `InvalidState`, an empty path `InvalidParams`, a path
that resolves to no PLC software `NotFound`. Before, all three — and any Openness failure — came
back as an empty list or a null, logged and nothing else. For `ExportBlocks`, `ExportTypes` and
`ExportBlocksAsDocuments` that was "No blocks found" with `success` true. `FindBlockRootGroup` is
gone; so are the catches that swallowed the finders' failures in `PortalBlocks.ExportBlocks`,
`PortalTypes.ExportTypes` and `PortalDocuments.FindBlocksOrNone`, which is gone with them. The
`null` branches of `GetBlocks`, `GetTypes` and `GetBlocksWithHierarchy` could no longer be reached
and are removed; the hierarchy tool now reports through `ToolFailure` like the others.

**An Openness failure while listing is not wrapped**: there is no error code for a failed read, and
`ExportFailed` would name the wrong thing. It reaches the tool, whose `ToolFailure` logs it and
answers `InternalError` with its message.

**Tests**: `Test4Software` gains `GetBlocks_`, `GetTypes_` and
`GetBlockHierarchy_UnknownSoftwarePath_ThrowsNotFound`; `Test5McpServer` gains
`ExportBlocks_UnknownSoftwarePath_ThrowsInvalidParams`. **Verified on 2026-09-29**: `Test3`, `Test4`,
`Test5`, `Test33` and `Test35`, 77/77. With the three finders put back to answering empty for an
unknown path, exactly the four new tests fail and no other.

**Review before committing, 2026-09-29.** The three bulk exports of the portal returned `null` when
no project was open, and the tools turned that into `InternalError`; with the finders throwing
`InvalidState` first, those branches were dead. `ExportBlocks`, `ExportTypes` and
`ExportBlocksAsDocuments` now return a non-null result, the last throws `InvalidState` below V20
instead of returning null, and the tools lost their `?? throw` and `== null` checks. The V20 constant
moved to `PortalDocuments.cs` and replaces the literal 20 in the single export too. The document
imports fail as `WriteFailed`, not `ExportFailed`: they write. The three files added on 2026-09-28
had LF, not CRLF as noted below; they have CRLF now. 0 warnings; `Test3`, `Test4`, `Test5`, `Test33`
and `Test35` 77/77.

**The next action.** The rest of batch 2: the portal bulk exports (`PortalBlocks.ExportBlocks`
118 lines, `PortalTypes.ExportTypes`), which still only log their per-block failures, the single
`PortalDocuments.ExportAsDocuments`, which answers `false` for a block it did not find, and the
`ImportBlock`/`ImportType` pair, which answer `false` for every failure — a write path. Also open:
`ExportBlock` with an unknown software path still says "Block not found".

---

### Batch 2, first item: the document imports stop swallowing their failures — 2026-09-28

**`Portal.ImportBlocksFromDocuments` returns a `DocumentImportReport`**, the import twin of the
export report from batch 1, and the tool carries its failures in `Failed`, with `failedBlocks` in
`Meta`, a sentence in the message and `success` false when there are any. The two empty catches are
gone. Each document that throws, returns no result, returns a state other than `Success` or returns
`Success` naming no block is recorded as `DocumentName: reason`; for a failed state the reason
carries TIA Portal's own `Messages`, which the code had never read. Blocks TIA Portal names are
counted even when the document also failed: after a `PartialSuccess` they are in the project.

**Found on the way, and worse than the empty catches**: a `groupPath` that does not exist was read
as the root. The group lookup answers null for "no such group" and for "no group asked for", and
both imports took null to mean the root — a mistyped group put the blocks at the top of the program
and the tool reported them imported. Now `NotFound`. The same outer catch-all also turned no project
open, an unknown software path, a missing directory and an invalid name filter into "completed: 0
blocks"; each now throws with its category through the single decoration point.

**`Portal.ImportFromDocuments` (single) returns nothing and throws with the reason** instead of
answering false, which let the tool say only "failed". Same checks, same `DocumentImportFailure`, so
the two tools cannot disagree about one document. The unused `preservePath` parameter of the bulk
method is gone.

**The imports moved to `PortalDocumentImport.cs`**; `PortalDocuments.cs` went from 438 lines to
about 300. The TIA version is checked against a named constant.

**Tests, new `Test35DocumentImport`**: a valid document imports (the bulk import had no test at
all); a file that is not a document is named in `Failed` and `success` is false; a group that does
not exist throws `NotFound`; `[` throws `InvalidParams`; the single import throws naming the
document. The valid document is `Test33DocumentExport`'s, made `internal`, because it is measured to
import. `Test33`'s fixture now relies on the single import throwing.

**Verified on 2026-09-28.** It compiles with 0 warnings; the build first failed on two CA1859
errors, `DocumentNames` and `ImportedBlocks` returning `IReadOnlyList` from private methods, now
`List`. The three new files had CRLF but no BOM; they have it now. `Test33`, `Test35`, `Test16` and
`Test5`: 62/62. Each fix was removed in turn and `Test35` run against it, and each time the test
named for it failed and no other: a missing group read as the root fails
`AGroupThatDoesNotExist_ThrowsNotFound`; an empty `Failed` fails `IsNamedInFailed`; the single import
not throwing fails `ThrowsNamingIt`; the outer catch-all answering an empty report fails both the
group and the `[` filter test.

**Uncommitted, on `work/bulk-tool-progress`**, on top of batch 1's commit `3126df4`.

**The next action.** The rest of batch 2: `McpServerBlocks.ExportBlock`'s empty catch, the log-only
catches, the commented-out code in `PortalDevices.cs`, and the portal bulk exports.

---

### The bulk tools: one progress reporter, and failed blocks named in the response — 2026-09-27

**The methods over 30 lines, measured first**: 91 of them by a heuristic scan (brace matching, not
Roslyn, so a count can be off by a line). 56 are between 31 and 40 lines; the six over 100 were all
bulk exports and imports inherited from upstream. The work is split into batches, each its own pull
request and each run against the TIA suite, because unlike the two file splits before it this
rewrites code that talks to TIA Portal. This is batch 1: the four bulk tools of the MCP layer.

**`ProgressReporter` replaces the hand-written notifications.** `ExportBlocks`, `ExportTypes`,
`ExportBlocksAsDocuments` and `ImportBlocksFromDocuments` each wrote out a dozen lines per progress
notification as anonymous objects, and three of them held an empty `catch` around the failure
notification. The reporter uses the SDK's typed `NotifyProgressAsync`, and a notification that
cannot be sent is logged and never thrown — progress is advisory. That fixed a defect the rewrite
first carried over: the tools awaited their notifications bare, so a channel that died after a
guarded import had written its blocks turned the success into an error, inviting a retry of a write
that had already happened. The anonymous
objects carried an `error` field the typed notification has not; nothing in the harness or the
dashboard reads it. Where the tools sent "exported N of M" and then "completed: N", which were
always the same N, they now send one.

**`ExportBlocksAsDocuments` names the blocks it could not export**, the last item of the debt
measured on 2026-09-24. The portal layer already collected every failure — a directory that cannot
be created, a stale document that cannot be removed, a licence, an exception — and only logged
them. `Portal.ExportBlocksAsDocuments` now returns a `DocumentExportReport` with the exported blocks
and those failures, and the response carries them in `Failed`, with `failedBlocks` in `Meta`, a
sentence in the message, and `success` false when there are any.

**Smaller, shared.** The four TIA version checks of the document tools are one
`RequireDocumentSupport`; the en-US pre-scan the single and bulk imports each wrote is one
`MissingEnUsWarning`; `BulkCall` carries the four values every bulk message needs. 91 methods over
the limit became 86;
every method in the four tools' files that this batch touched is now under 30 lines. 0 warnings.

**An invalid name filter now reaches the caller as invalid input**, found when the user asked
whether this batch was free of bugs and a test was written to show it. It was wrong twice over.
`Portal.FindBlocks` and `FindTypes` caught every exception, the `InvalidParams` that `NameFilter`
throws included, and returned an empty list — so `[` answered "no blocks found", a shorter list that
looks complete. And the tools mapped whatever did reach them to `InternalError`, "retry". The finders
now let a `PortalException` through, and `GetBlocks`, `GetTypes` and the four bulk tools send every
failure through one `ToolFailure`, which keeps a `PortalException`'s category. Other exceptions in
the finders are still logged and swallowed; see below.

**Tests.** `Test34ProgressReporter`: no token sends nothing; a notification that cannot be sent is
logged, not thrown. `Test33DocumentExport` gains
`ExportBlocksAsDocuments_ADocumentThatCannotBeWritten_IsNamedInFailed`, which holds the target
document open with no sharing so the export cannot write it. `Test5McpServer` gains
`<Tool>_InvalidFilter_ThrowsInvalidParams` for `GetBlocks`, `GetTypes`, `ExportBlocks`,
`ExportTypes` and `ExportBlocksAsDocuments`. Each fix was removed and its test run to see it fail:
emptying `Failed` fails the first; disabling `ToolFailure`'s portal branch fails all five filter
tests; restoring `FindBlocks`' catch-all fails the three block ones.

**What swallows errors, measured by a scan of every catch that does not rethrow**: 3 empty and 7
that only log, all inherited, besides the one in `ProgressReporter` that is deliberate.
- Empty: `McpServerBlocks.ExportBlock` ("Best-effort suggestions only"), and two in
  `PortalDocuments.ImportBlocksFromDocuments` — **a write path**: a block that fails to import is
  skipped in silence and the tool answers "completed" with fewer blocks.
- Log-only: `Portal.cs` 167 and 202, `PortalBlocks.cs` 190 (Openness failures in `FindBlocks`) and
  215, `PortalDocuments.cs` 375 and 431, `PortalTypes.cs` 163.
- Commented-out code, which CLAUDE.md forbids: `PortalDevices.cs` 87–90.

**Uncommitted, on `work/bulk-tool-progress`**, cut from `main` after PR #31.

**The next action.** Batch 2 is the swallowed errors above, before any more method lengths, because
they are defects rather than shape — the silent import first, since it writes. It takes the portal
bulk methods with it (`PortalBlocks.ExportBlocks` 118 lines, `PortalTypes.ExportTypes` 101,
`PortalDocuments.ExportAsDocuments` 94, `ImportBlocksFromDocuments` 76) and the single-item exports
of the MCP layer (`ExportBlock` 90, `ExportType` 48). Then `Program` and `CliOptions`; then the
31–40 line methods one by one, saying so where splitting one would make it less clear. Then the
GRAFCET timer instance DB, then GEMMA.

**Not addressed, and worth knowing for "scalable"**: the bulk tools report progress only at the
start and the end, because the portal methods take no progress callback; and none of them takes a
`CancellationToken`, which CLAUDE.md asks of every long operation. Both need the portal signatures
to change, so they belong with batch 2.

---

### Responses split into one class per file, and the order before installing — 2026-09-27

**The order, decided by the user today.** The installation on a clean machine — phase 5b's blocking
criterion — waits. First the project is finished and polished: the rest of the structural debt, the
GRAFCET skill's open item, GEMMA, and the whole battery passed repeatedly. Installing something
still changing would only measure what is about to change.

**`main` measured before touching anything**, after PR #30: Governance 209/209, Spec 44/44,
OPC UA 33/33, harness 285/285, and the TIA suite 277 passed, 0 failed, 4 skipped in 16 min 34 s.
The four skipped are the `[Ignore]`d ones: three multiuser-session tests without an asset, and the
from-scratch fixture whose hardware V20 cannot compile.

**`Responses.cs` (683 lines, 51 classes) is now `ModelContextProtocol/Responses/`**, one file per
class, and the two OPC UA responses that already had files of their own moved in beside them: 53
files, the largest 46 lines. Namespace unchanged, so no caller changed. Moved by a script that
asserted every non-blank line of the original landed in exactly one file, in order; the only lines
added are each file's `using` directives and namespace. The analyzers treat an unnecessary `using`
as an error and a missing one does not compile, so the headers are exact. 0 warnings.

The comment that marked where the inherited types ended had nowhere to live once the file was gone.
It moved to the remarks of `ResponseMessage`, stated as a rule that was then checked on every file:
the 32 descendants without XML doc are upstream's, unsealed, with setters wherever they hold data;
the 21 documented ones are sealed and have none.

**Not run**: the TIA suite, since no type, member or namespace changed.

**Uncommitted, on `work/split-responses`**, cut from `main` after PR #30.

**The next action.** The methods over 30 lines; then bulk document export reporting per-block
failures in its response; then the GRAFCET timer instance DB; then GEMMA.

**Left running on the machine**: nothing.

---

### McpServerWrites split by area, and the list of writes kept by the file name — 2026-09-25

**The first item of the structural debt measured on 2026-09-24**, taken once the four open branches
had merged (PRs #26 to #29) so that the split could not turn every merge into a conflict.

`McpServerWrites.cs` had reached **1,824 lines**. It is now eleven files: `McpServerWrites.cs` keeps
the class remarks and `ApplyChange`, and ten `McpServerWrites.<Area>.cs` hold the rest — `Network`,
`Devices`, `Simulation`, `CompileAndDownload`, `Tags`, `Scl`, `Project`, `Import`, `Documents`,
`WatchTables`. The largest is 294 lines. Download sits with compilation rather than with PLCSIM
because it shares the job and report helpers with the two compile tools, and because it kept
`Simulation` under the 300-line limit.

**The prefix is the property, not a convention.** What made the single file worth keeping was that
the whole list of what this server can change was one place to read. Named after their areas alone,
the new files would have scattered that list back among the read tools; with the prefix, *every tool
that writes is in a file whose name starts `McpServerWrites`*, and the remarks in `McpServerWrites.cs`
and `McpServer.cs` now say so. `GuardedTool.Run` is still called from those files and no other.

**A move, not a rewrite.** The members were moved by a script that asserted every line of the
original landed in exactly one place, and a second check compared the non-blank lines before and
after: none missing. The only lines added are each file's header; the only lines removed are
`using` directives the analyzers reported unnecessary. 0 warnings. 35 guarded tools plus
`ApplyChange`, as before. **Not run**: the test suites, since no behaviour changed; `Test16GuardedWrites`
finds the tools by reflection, not by file.

**Uncommitted, on `work/split-mcpserver-writes`**, cut from `main` after PR #29. It also carries
the `CLAUDE.md` rule forbidding attribution to Claude in commits and pull requests, written on
2026-09-25 and left for this package.

**The next action.** The rest of the debt, in the agreed order: `Responses.cs` (683 lines, inherited
from upstream) into one class per file; then the methods over 30 lines; then bulk document export
reporting per-block failures in its response rather than only in the log.

**Left running on the machine**: nothing.

---

### A GRAFCET skill: read, check, draw and program sequential charts — 2026-09-24

**Not a tool of the server and not part of the knowledge layer**, by the user's decision the same day:
`KNOWLEDGE-LAYER.md` now says method skills sit outside it and never answer hardware or safety
questions, and the skill says so too. `.claude/skills/grafcet/` plus
`harness/src/grafcet/`, run as `npm run grafcet`. It reads a chart from the text notation or from
LAD exported as SIMATIC SD documents, checks it, draws it with the IEC 60848 symbols as a
self-contained HTML page, and writes set/reset LAD back as `.s7dcl`. The tool count is unchanged.

**It was built from a real class project, and it finds that project's faults on its own.** Run on
the student's original export with the original tag table, it reports the six unquoted operands, the
steps written with plain coils (drawn as a transfer broken into three pieces), the set with no reset,
and an `R_BF "X31", n := 15` that cleared another conveyor's steps and missed five of its own — the
one fault no compiler reports, found by hand the same afternoon. On the corrected export it draws the
whiteboard, and flags two transient evolutions the whiteboard really has.

**Grounded in current sources, dated.** IEC 60848:2013 ed. 3.0 is the edition in force, with a
stability date of 2028 per the IEC webstore; there is no 2025 edition. The interpretation choices
follow Mroß et al. (2023) and González-Rodríguez et al. (Research Square, 2025-10-01, CC BY 4.0).
S7-GRAPH is S7-1500 only per the S7-1200 V20 manual (11/2024), which is why the skill targets
set/reset. The reference files paraphrase and cite; the standard is not in the repository.

**Verified.** 0 type errors; harness **278/278** with 71 new tests, one per check rule. Six
mutations were made and reverted: five failed the test that names them; the sixth, a lone junction in
a one-coil initialisation, went unnoticed because no test chart has a sequence of a single step.
Generated LAD was imported into a throwaway copy of the project through Openness: all three
blocks import, and the initialisation and outputs blocks compile.

**Measured on TIA Portal V20 today**, and written into `reference/set-reset-lad.md`:
`ExportAsDocuments` exports a block that does not compile (SimaticML export refuses); a project
folder path over 143 characters cannot be opened; a lone `wire#w1` is refused on import ("Pin 'in'
connection is missing"); a generated TON compiles only once its IEC_TIMER instance DB exists, and
import does not create it.

**Open, in order.**
- Creating a timer's instance DB automatically is not measured: the attempt was blocked by the
  Openness permission prompt, which reappears whenever the calling executable is rebuilt.
- `ExportBlocksAsDocuments` skipped inconsistent blocks by its own check although Openness
  exports them. Fixed by PR #28: they are exported and listed in `Inconsistent`.

**Committed on `work/grafcet-skill`**, rebased onto `main` after PR #28, and pushed;
the pull request is the user's.

**Left running on the machine**: nothing. The TIA Portal open with the class project is the user's.

---

### Export as documents no longer hides a block that does not compile — 2026-09-24

**The finding.** `ExportBlocksAsDocuments` skipped every inconsistent block, with a comment saying
TIA "generally won't export them", and told the caller nothing: the block was simply absent. Measured
through Openness on TIA Portal V20 the same day, SIMATIC SD export *does* export a block that does not
compile — only SimaticML export refuses. And a document is the only way to read a broken block, which
is exactly when someone needs to. Found while correcting a class project whose three broken blocks
came out of the bulk export as zero files.

**The change, and the rule it amends.** The bulk document export now exports inconsistent blocks and
reports them in a new `Inconsistent` list (plus `inconsistentBlocks` in the meta and a sentence in
the message), the same field `ExportBlocks` already had. `CLAUDE.md`'s rule "bulk exports skip
inconsistent items" gains its one exception, written next to it: SD export exports them and still
lists them — never skipped silently, never passed off as working. SimaticML exports are unchanged.

**Tests.** `Test33DocumentExport` (named past phase 8's `Test32` so the two branches do not collide)
builds its own broken block — a LAD function whose TON names an instance DB that does not exist,
the shape met in practice — asserts it does not compile, then asserts the bulk export writes its
document and reports it inconsistent. 0 warnings; governance **203/205** (the two index lookups skip
in a worktree, as before); TIA **263/267 in 16 m 45 s**, the usual four skipped, 0 failing, both new
tests found by name in the TRX, no orphan portal process. With the old skip put back, both new tests
**failed** (0/2); with the fix restored they pass again (2/2).

**Cleaned while there, behaviour unchanged.** The method the change sits in was 148 lines with a
line of commented-out code and an unfounded "TIA portal crashes" comment. It is now seven methods
of at most 30 lines, with the XML doc the portal layer requires; the two tests above were run
again against it and pass.

**Noticed, not changed.** A LAD document with no titles or comments imported without an `.s7res`
(2026-09-24). `CLAUDE.md` says LAD import needs the `.s7res`; that holds when the document refers to
multilingual texts, and was not tested beyond this.

**Merged into `main` as PR #28.**

**Left running on the machine**: nothing of this session. The TIA Portal with the class project is
the user's.

---

### Phase 9 opens: a running controller can be read over OPC UA — 2026-09-23

**Eighty-six tools** with phase 8's watch tables, which this branch was rebased onto.
`BrowseOpcUaServer` lists what a CPU publishes and `ReadOpcUaValues` reads it. They read and
nothing else: no write, no method call, no subscription.

**Rebased onto `main` on 2026-09-25**, after PR #26 merged the watch tables. The only conflicts
were this file and the README's tool count: 86, of which 50 read and 36 write, 35 of those guarded.

**A third assembly, `TiaMcpServer.OpcUa`**, for the reason the portable one exists: nothing in it
needs TIA Portal, so nothing in it may need TIA Portal to build. It references the portable
assembly and the OPC Foundation client stack (1.5.378, MIT, no known vulnerabilities) and never
`TiaMcpServer`. Its tests start a real OPC UA server in the test process, from the same stack,
shaped like a Siemens data block, so they run on CI, which now has a third safety step.

**Three rules, taken with the user before any code**, each with a test that names it:

- **The endpoint is in the policy**, as `opcua/<host>:<port>`, through the same `policy.json` the
  writes use. Reading changes nothing, but it is contact with a machine, and a mistyped address
  reaches whatever answers there. `ChangeTarget` builds the name, so `PLC_0/*` cannot be read as a
  rule about the network. Deny by default, and Workshop rules may not use wildcards, so a real PLC
  is always named in full.
- **Secured endpoints only.** One with no message security has no certificate worth checking and
  carries values anyone on the wire could alter, so it is refused with the CPU setting to change.
- **The server's certificate is pinned on first contact** in `.tia-mcp/opcua/pinned-servers.json`.
  A different certificate at the same address is refused, naming both thumbprints, until a person
  deletes the line. No tool forgets a pin: one that could would undo the check in one call. An
  unreadable pin file refuses everything rather than reading as empty, which would count as a
  first use.

**Checked by breaking it, not only by running it.** 33 OPC UA tests passed first time, which is
exactly when this repository has learnt not to believe them. Four mutations, each reverted: a
changed certificate accepted, an unsecured endpoint accepted, values formatted in the current
culture, and the pin keyed wrongly so every connection is a first use. Each one failed the test
that names it. The analyzers refused the first two attempts at mutating, as dead code, which is
worth knowing the next time something is mutated here.

**Then the built server was driven over stdio, on both paths.** Refused: an unlisted endpoint
comes back as a response with `outcome: Refused` and the line to add to the policy, and a URL with
another scheme as `InvalidParams`. Allowed: against the test server, started from a small host
outside the repository, the top level browsed, the data block browsed, its node ids read back
with their quotes intact, `0.5` read as `0.5` on this es-ES machine, a misspelt node reported as
`BadNodeIdUnknown` beside four good values, the pin written, and the client's certificate created.
That run also exercised the executable's own binding redirects, which no unit test does.

**Running it found two defects that the tests had not.** `opc.tcp://localhost:` with a colon and no
port parsed as port `-1`, so the policy target read `opcua/localhost:-1`. It is refused now, with a
test. And **the client's private key was not ignored by git**: `.tia-mcp/opcua/own/private/*.pfx`
would have been committable. `.gitignore` now covers `.tia-mcp/opcua/`, checked with
`git check-ignore` against a real path.

**Everything is green that can run without TIA.** 0 warnings across the solution; governance
**203/205** with 2 skipped (the two real documentation lookups report inconclusive in a worktree
with no `node_modules` and no index; they passed on `main`), specification **44/44**, OPC UA
**33/33**. **Not run**: the TIA suite, which gained two tests in `Test16GuardedWrites` asserting
both OPC UA tools refuse under no policy. `AssemblyHooks` and that class now register the OPC UA
services, since a container without them would fail on those tools with a DI error.

**What is not known yet, and it is most of what matters.** Nothing here has spoken to a Siemens
CPU. Three things are guesses until then: that PLCSIM Advanced's OPC UA server offers a secured
endpoint once a policy is enabled in TIA Portal; that the CPU accepts this client's self-signed
certificate, either automatically or once trusted by hand; and that a data block member's node id
is `ns=3;s="DB"."Member"` as documented. INSTALL.md says what to set on the CPU, including the
OPC UA runtime licence. The certificate check accepts only "untrusted"; an expired or wrong-host
certificate stays refused with the stack's own reason, and a CPU whose clock is wrong may hit that.

**Merged into `main` as PR #27.**

**The next action, in order.** Close TIA Portal and run the TIA suite on this branch, which has
not run it since `Test16GuardedWrites` gained the two OPC UA refusals. Then enable the
OPC UA server on the PLCSIM controller the harness uses, list `opcua/192.168.0.1:4840` in a policy,
and read a tag the cell writes — the measurement that turns this from a client that talks OPC UA
into one that reads a CPU.

**Left running on the machine**: nothing from this session. The two TIA Portals and the
`TiaMcpServer` that were open are the user's.

---

### Watch and force tables, and what Openness will not let anybody write — 2026-09-22

**Verified against TIA Portal on 2026-09-23.** 0 warnings; TIA **273/277 in 19 m 56 s**, 4 skipped
(the same four as always), 0 failing, no orphan portal process. All ten tests of
`Test32WatchTables` ran and passed, which was checked in the TRX log by name rather than read off
the total. The suite went from 265 tests to 277 and from 261 passing to 273, so everything added
here was executed. Governance was **209/209** the day before.

A TIA Portal was opened by hand twelve minutes into the run. The suite's own portal was already up
and nothing failed, but that is luck rather than a property: the connection tests attach to any
running portal, so a run with a second one open is not a clean run.

**Eighty-four tools**, on the branch `work/phase-8-crossrefs`' successor `work/phase-8-watch`:
`GetWatchTables`, `GetWatchTable` and `ExportWatchTable` read, `CreateWatchTable` and
`ImportWatchTables` write through the guard. README says 84 tools, 48 that read and 36 that write,
35 of those guarded.

**The measurement that decided the shape of it, and it cost two runs.** A row with an address
**cannot be created through Openness at all**. Asked what it will make in a table's `Entries`, TIA
Portal V20 answers in as many words:

```
does not offer to create a PlcWatchTableEntry in 'Entries'. It offers: PlcTableCommentEntry
```

The generic composition create had already been refused outright before that
(`'Create' is not supported by type PlcTableCommentEntryComposition`), although the interface it
implements declares the method and the XML documentation describes it. So rows arrive the way LAD
blocks do: as a document that is imported. `ExportWatchTable` writes one out and `ImportWatchTables`
reads one back, and **Siemens publishes no schema for the format** — `PublicAPI/V20/Schemas` has
blocks, interfaces and technological objects and no tables at all, so an exported file is the only
specification there is.

**That is a narrowed scope, and the narrowing was agreed rather than assumed.** The slice was
authorised with forcing included; writing rows turned out to be impossible, and the choice taken
was the export/import pair over guessing at an unpublished format.

**Three more things measured before any of it was written.** The force table can be neither created
nor deleted — its composition has no `Create`, `PlcForceTable` has no `Delete` — because a program
has exactly one and TIA Portal makes it; `TestProject1` does have one. Every property of a row is
read-only in C#, so rows are read through the attribute bag. And a watch table *can* be created and
deleted freely, which is why `CreateWatchTable` exists and `CreateForceTable` does not.

**One rename, and it belongs to this slice.** `DeviceParameterConfigurator` became
`EngineeringAttributeWriter`, paired with the `EngineeringAttributeReader` that was already there.
Its signature always took an `IEngineeringObject`; only the name said "device", and a name that
lies about what a class accepts is how the same safety check comes to be written twice.

**The modify trigger is deliberately not exposed.** Openness has eight and TIA's default is the one
people use, so it would have added a way to get a row wrong for a capability nobody asked for.

**Merged into `main` as PR #26.**

**Left running on the machine**: nothing.

---

### Phase 8 opens: a block can be asked who calls it — 2026-09-22

**Seventy-nine tools.** `GetCrossReferences` answers *who calls this block*, which is the question
to ask before rewriting one. A model handed a block's source sees everything the block does and
nothing about what depends on it, so the one change it cannot judge alone — renaming a parameter,
dropping an output, reordering an interface — is exactly the one it is most likely to make.

**Three lists, not one.** What uses the block, what the block uses, and everything else. The third
is the one worth explaining: Openness has thirteen relations and two of them are those, so a
reference filed under any of the other eleven would vanish if the report kept only the two it
recognises — and an empty "used by" list is precisely the answer a caller acts on before deleting
something. Dropping it would be the read-side version of a silent default, so it is kept and named
by whatever relation TIA reported.

**Two things were guesses this morning and are measurements now.** Openness offers both
`Location.Name` and `Location.ReferenceLocation` as candidates for *where* a use happens, and the
documentation separates them by no more than the wording of one sentence; `ReferenceLocation` was
taken and a test asserts a real call carries one, so the wrong choice would have failed loudly
rather than printed a blank column. The direction was the other: `Uses` and `UsedBy` are one letter
apart in the source and opposite in meaning, and both ends of the same call are asserted separately.

**The relation under test is built, not found.** `Test31CrossReferences` writes two blocks through
SCL, one calling the other, compiles, and then asks. A test that looked for a call inside
`TestProject1` would have been measuring what the sample project happens to contain. The program is
compiled first because cross-reference data is derived rather than stored; whether the compile is
strictly required was not isolated, and the class doc says so instead of implying it was.

**Everything is green.** 0 warnings; governance **205/205 in 6 s**, TIA **261/265 in 19 m 29 s**
with 4 skipped, 0 failing and no orphan portal process. The suite went from 260 tests to 265 and
from 256 passing to 261, so all five new TIA tests were executed and none was skipped. README says
79 tools: 45 that read, 34 that write.

**Blocks only, deliberately.** Tags and types offer the same Openness service and deserve the same
tool, but each is its own measurement and this slice is about calls.

**Uncommitted, on a branch.** `work/phase-8-crossrefs`, cut from `main` after PR #24 merged phase 7.

**The next action.** The rest of phase 8: watch and force tables, created offline. After that,
phase 9 — reading a real CPU over OPC UA, which reads and does not command.

**Left running on the machine**: nothing.

---

### Parameters, and a debt written this morning paid the same day — 2026-09-13

**Seventy-eight tools.** `GetDeviceParameters` lists what a device item can actually be told to do
and `SetDeviceParameter` sets one: cycle, start-up behaviour, protection level, whatever the device
exposes. Openness keeps device settings in an attribute bag rather than as typed properties, so one
pair of tools covers everything instead of one tool per setting.

**The type comes from the value that is there now, not from the caller.** An MCP caller can only
send text unambiguously, and `SetAttribute` takes an object and decides afterwards whether it liked
it. So `ParameterValueParser` converts text to the type the attribute already holds, and a failure
names that type — or, for an enumeration, the words it accepts, which are spellings that appear in
no documentation a model has read. It lives in the portable assembly, so ten governance tests cover
the conversion without TIA Portal anywhere near it.

**A read-only attribute is refused before TIA is asked.** Most of what a device reports describes it
rather than configures it, and Openness answers that mistake with the same failure it gives for a
misspelt name. The refusal here says which it was, and a missing name comes back with the ones that
look like it.

**And the debt from this morning is paid.** `ModuleRemover` had to admit in writing that a removal
could not record a module's parameters, because nothing could read them into a form that outlives
the project. Now it can, so `UnplugModule` records them — and `Test30Parameters` proves it by
unplugging a card and finding its parameters in the backup. The class doc says what changed and why
it was honest to admit it at the time.

**Everything is green.** 0 warnings; specification **44/44**, governance **195/195**, TIA
**255/259 in 11 m 19 s** with 4 skipped and 0 failing, no orphan portal process. README says 78
tools: 44 that read, 34 that write, 33 of those through the guard.

**One decision worth keeping.** `ObjectAttribute` was moved to the portable assembly so the backup
writer could be tested there, and moved straight back: the portable project does not suppress
CA1711 and adding the suppression would have put new debt into the one project whose ledger is
short. The writer went to the adapter instead, and the logic worth testing — the conversion — is
what stayed portable.

**A review on 2026-09-14 found a number written ten times larger, and fixed it before it shipped.**
`ParameterValueParser` used `Convert.ChangeType`, which admits a thousands separator: measured, it
reads '0,5' as 5. This machine is `es-ES`, so `GetDeviceParameters` printed a half as 0,5, and a
caller copying that into `SetDeviceParameter` would have set five and read it back as a success.
The parser now takes the narrow styles `SimulationTagValueParser` already learnt to use, and a new
`ParameterValueFormatter` prints values invariant in the read, the write's answer and the backup.
The same review fixed three smaller things: Openness is handed the attribute's own spelling rather
than the caller's case, the parameter record takes the resolved item instead of quietly skipping
when a second lookup finds nothing, and `UnplugModule`'s description no longer says parameters are
lost. `GetDeviceParameters` moved to `McpServerParameters.cs`, because it had pushed
`McpServerDevices.cs` past 300 lines. One thing is left as a guess and says so: Siemens documents no
exception for `SetAttribute`, so every failure of it is still reported as a refused value.
Build: 0 warnings, and everything is now measured rather than assumed — 2026-09-21:
specification **44/44**, governance **199/199** in 8 s, TIA **256/260 in 21 m 20 s** with
4 skipped, 0 failing and no orphan portal process. The fourteen tests of
`ParameterValueParser` and `ParameterValueFormatter` pass, including the one that names the
bug — `Parse_ADecimalWrittenWithAComma_IsRefusedRatherThanReadAsThousands`. `Test30Parameters`
ran too: the suite went from 259 tests to 260 and from 255 passing to 256, so the new TIA test
was executed and not skipped. The run took twice as long as the 11 m the unplug slice measured;
nothing was changed to explain it, so it is written down rather than explained away.

**Uncommitted, on a branch.** The unplug slice reached `main` through PR #23; this one sits in the
working tree of `work/phase-7-parameters`, verified and waiting for its commit and pull request.

**The next action, chosen: phase 8.** `CrossReferenceService.GetCrossReferences` answers *who calls
this block*, which is the question to ask before a model rewrites one, and offline watch and force
tables belong with it. Phase 7's last item — importing GSD/GSDML for third-party devices — is left
deliberately: it is worth doing only if the cell carries third-party devices.

**Left running on the machine**: nothing.

---

### Phase 7 closes: a rack can be taken apart, and what a backup cannot restore is written down — 2026-09-13

**Seventy-six tools.** `UnplugModule`, `MoveModule` and `CopyModule` finish the hardware slice.
Racks can now be built, read, addressed and taken apart, which is the whole of what phase 7 set out
to do apart from parameters.

**The decision unplugging needed, taken and written into the tool description.** `hardware/modules.txt`
records a module's slot, its order number and the addresses it occupied — exactly what `PlugModule`
and `SetModuleAddress` need to put an identical card back, and the removal answers with that recipe
so nobody has to go and find the file. It does **not** record parameters set by hand in TIA Portal,
because this server does not write them and a record of settings nothing can restore would be a
promise it cannot keep. A test puts the card back from the returned record rather than asserting the
text looks right.

**Two refusals that are ours, not TIA's.** A built-in item is part of the device and cannot be
unplugged at all. The CPU *can* be, and is refused: removing it takes the program with it, which is
a decision about the whole station and not one a tool named after modules should be able to take by
accident.

**Moving is not unplugging and plugging again, which is why both exist.** A move keeps the module
and everything configured on it; the pair loses all of it. A copy carries the original's parameters
too — a card configured once and repeated is exactly what a four-station cell is made of — and TIA
names the copy itself, so the name is read back rather than assumed. Neither displaces anything: a
slot with something in it is refused with the occupant named.

**Everything is green.** 0 warnings; specification **44/44**, governance **185/185**, TIA
**244/248 in 11 m 25 s** with 4 skipped and 0 failing, no orphan portal process. README says 76
tools: 43 that read, 33 that write, 32 of those through the guard.

**Uncommitted.** The branch `work/phase-7-unplug` holds this; `main` carries phases 6 and the rest
of 7 through PRs #20, #21 and #22.

**The next action.** Parameters through `SetAttribute` — cycle, start-up, protection — which is what
is left of phase 7 and also what would let a removal record more than it does today. After that,
phase 8: `CrossReferenceService.GetCrossReferences`, which answers *who calls this block* before a
model rewrites it.

**Left running on the machine**: nothing.

---

### A plugged card now has an address, and the unit was not in the signature — 2026-09-13

**Seventy-three tools.** `GetIoAddresses` reads what every module of a rack occupies in the process
image, as `%I` and `%Q` spans, and `SetModuleAddress` moves one range to another start byte. This is
the half of plugging a card that the program can see: a tag bound to `%I0.0` reads whichever module
starts at byte 0, so until today a card could be plugged and then addressed only by luck.

**`Address.Length` is in bits, and nothing but running it could have said so.** A 32-channel input
card reports 32, not 4. The unit appears in no signature, no type and no name, and reading bits as
bytes would have understated every range eightfold — a four-byte card printed as one byte, and every
span beside it wrong. `Test28Addresses` asserts 32 against a real card, so the day it changes,
something fails and says which.

**Only the start moves.** The length belongs to the module — a 32-channel card occupies four bytes
and no argument changes that — and offering to set it would invite a range describing hardware that
does not exist. A module with two ranges of the same kind is refused rather than guessed at, with
both starts printed.

**The read covers the whole rack, not one module, because the question is never about one card.**
"Where can this one go" is answered by what the others already occupy. It is aimed the way
`GetPlugLocations` is and goes through the same `Items` enumeration, so the two reads describe one
rack between them rather than two that look alike.

**The backup grew a column rather than staying a receipt.** `hardware/modules.txt` now records each
module's spans beside its slot and order number: a backup taken before an address moves that does
not contain the address is a record of everything except the thing being changed. The snapshot
carries the same file, so a card silently moved from `%I0.0` to `%I64.0` shows up in a diff.

**Everything is green.** 0 warnings; specification **44/44**, governance **185/185**, TIA
**229/233 in 14 m 7 s** with 4 skipped and 0 failing, no orphan portal process. README now says 73
tools: 43 that read, 30 that write, 29 of those through the guard.

**Uncommitted.** The branch `work/phase-7-addresses` holds this work; `main` carries phase 6 and the
first slice of phase 7 through PRs #20 and #21.

**The next action.** What is left of phase 7: `PlugCopy`, `PlugMove` and `DeviceItem.Delete` —
unplugging is destructive and gets its own decision about backups — and then parameters through
`SetAttribute`: cycle, start-up, protection.

**Left running on the machine**: nothing.

---

### Phase 7 begins: the server can build a rack — 2026-09-13

**Seventy-one tools.** `GetPlugLocations` reads a rack slot by slot and `PlugModule` puts a module
in one, which is the line between editing a station somebody else built and building one. Until
today a device could be created from an order number and nothing could be done to it afterwards.

**The read returns free and occupied slots as one list, and that is the whole design.** A caller
shown only the free positions cannot tell a rack it has already filled from a rack that refuses
everything, and the order number to copy for another card like the one in slot 2 is printed in that
same row. `CanPlugNew` is asked before `PlugNew` for the matching reason: Openness reports every
refusal as one generic failure, and "the slot is taken" and "this rack does not accept that module"
need different answers, so the refusal names the free slots.

**Running it found two things, both of which are TIA's behaviour rather than ours.**

First, **the modules of a rack are `HardwareObject.Items`, not `HardwareObject.DeviceItems`.** The
container's `DeviceItems` came back empty while `GetPlugLocations` was reporting slot 1 as taken, so
the first version of the reader printed a rack in which the CPU itself did not appear. Nothing in
the signature distinguishes the two collections; only running it does.

Second, **a free slot is not a slot that accepts a given module.** Slot 0 of an S7-1500 rack reads
as free and refuses an input card, because it belongs to the power supply. That is not a defect in
the read — it is why the refusal lists the free slots instead of claiming to know which mistake was
made — but it does mean a test wanting somewhere to put an IO card has to ask for one after the CPU.

**The backup had to be a new file, and it turned into the third thing a snapshot holds.** A hardware
write recorded against the network table would be a receipt for a change that table does not
describe, so `hardware/modules.txt` now records every module, its slot and its order number — and
`ExportSourceSnapshot` writes it too. The program says what runs, the network table says where it
talks, and this says what it runs on: the same blocks on a rack with a different input card are a
different system, and nothing in the export would have shown it.

**One rule about paths moved rather than being copied.** Two readers now build device paths, and the
rule that a device name containing a separator cannot be part of one lives in
`ProjectPath.AddressableDeviceName`, where both ask for it. A rule two callers spell separately is a
rule that holds until somebody edits one of them — which is how the same defect was found twice in
this repository already.

**Everything is green.** 0 warnings; specification **44/44**, governance **184/184**, TIA
**217/221 in 11 m 59 s** with 4 skipped and 0 failing, no orphan portal process. README's tool count
was stale and now reads 71: 42 that read, 29 that write, 28 of those through the guard.

**Uncommitted, and it is the user's to commit.** The branch `work/phase-6-network-and-tags` holds
subnets, tag tables, PROFINET names and this first slice of phase 7, all in the working tree.

**The next action.** The rest of phase 7: `PlugCopy`, `PlugMove` and `DeviceItem.Delete` — unplugging
is destructive and gets its own decision, like editing a tag did — and then parameters through
`SetAttribute`: cycle, start-up, protection.

**Left running on the machine**: nothing.

---

### PROFINET names close phase 6, and one attribute nothing could have verified — 2026-09-13

**Sixty-nine tools, and phase 6 is done.** `SetProfinetDeviceName` writes the name an IO controller
resolves over DCP before it talks IP, and `GetNetworkTopology` now prints the name every node holds,
as a sixth column. Until today an interface could be put on the right subnet at the right address
and still never join its IO system, because the one property that decides which physical station
answers could only be typed into TIA Portal by hand.

**It is not a second spelling of the address, and the tool description says so.** A controller looks
the name up first and addresses IP afterwards; a station whose project name differs from the name
burned into the hardware stays dark, and the diagnostic for it points nowhere near the name. That is
why the name went into the snapshot as well: `network/topology.txt` recording the address but not
the name recorded half of what decides which machine answers, and a rename would have produced an
identical file.

**Setting a name turns off TIA's automatic naming, and that is not a separate decision.** TIA
derives the device name from the interface unless told not to, and a name written while it is
deriving does not survive. So `ProfinetDeviceNaming` clears `PnDeviceNameAutoGeneration` first and
then writes, in that order, every time.

**The one thing here that no amount of reading could check is the spelling of an Openness
attribute.** `PnDeviceName` is not in any signature — it is a string looked up in an attribute bag —
so a typo would not fail a build, would not throw, and would return an empty name for every node for
ever. `GetNetworkTopology_ThePlcProfinetInterface_CarriesADeviceName` is the test that measures it:
the fixture PLC has a generated PROFINET name before anybody sets one, so an empty column means the
attribute is wrong rather than the project bare. It passed on the first run, which is what makes the
rest of the feature believable. A node that has no such attribute is told which attributes it does
have, for the same reason: "not a PROFINET node" sends somebody back to TIA Portal to find out which
of its interfaces is.

**One rule of CLAUDE.md is bent, deliberately.** `NetworkNodeInfo` now takes six constructor
parameters, past the limit of four. A parameter object for a six-field immutable DTO would be three
layers to read one row of a table, which the rule's own closing note says not to do. The sixth is
optional and defaults to empty, because most nodes genuinely have no PROFINET name.

**Everything is green.** 0 warnings; specification **44/44**, governance **171/171**, TIA
**205/209 in 15 m 14 s** with 4 skipped and 0 failing, no orphan portal process.

**Uncommitted, and it is the user's to commit.** The working tree holds three slices of phase 6 —
subnets, tag tables and now PROFINET names — on `main`. They belong on a branch and in a pull
request before anything else is built on them.

**The next action.** Phase 7, the big one: `HardwareObject.PlugNew`, `CanPlugNew`,
`GetPlugLocations` and `DeviceItem.Delete` — racks, modules, IO cards. Today a device can be created
from an order number and nothing can be done to it afterwards.

**Left running on the machine**: nothing.

---

### Tag tables, and a silence in TIA Portal worth knowing about — 2026-09-05

**Sixty-eight tools, and phase 6 is done but for PROFINET device names.** `GetTagTables` and
`GetTags` read the names a program uses; `CreateTagTable`, `CreateTag` and `CreateConstant` author
them. They have been exported since the snapshot existed and could not be created until today, so a
program this server generated could only refer to tags somebody had typed into TIA Portal by hand.

**Everything is aimed with a path.** A tag is `Default tag table/Start`, or `Cell/IO/Start` when the
table sits in a group — the table is part of the tag's identity, and a bare name would land it in
whichever table the code happened to pick. `TagDefinition` refuses a bare name before anything
opens, and creating a table creates the groups above it, because a caller building a program from
nothing should not have to discover the missing group by failing.

**Nothing overwrites.** Creating the same tag twice reports the one that is there, which is the
idempotence every write here owes its callers; a name held by something *different* is refused with
both spellings named. Tags and constants share one namespace, so the refusal says which of the two
holds the name — Openness reports that collision as a generic failure, and a caller told only
"creation failed" goes and looks at the data type.

**Then the measuring found something that is not our bug and matters more than one.** A test written
to prove that a misspelt data type is refused found that **Openness stores it**: `NotAType` was
accepted, saved, and listed back verbatim. The test was rewritten to expect the compiler to catch
it, and **the compiler does not either** — `CompileSoftware` answered success with "No block was
compiled. All blocks are up-to-date". A software compile compiles blocks; it does not validate tag
tables.

So a typo in a data type produces a tag that exists, lists and exports, in a project that says it is
fine. The server does **not** refuse it, and that is deliberate: it has no list of the types this
CPU accepts — a program's own PLC data types and arrays are among them — and inventing one would
refuse valid input, which is worse. What it does instead is say so in `CreateTag`'s own description,
so the caller copies a spelling from `GetTags` rather than inventing one. The test asserts the
silence, so that the day TIA Portal starts catching it, something fails and says so.

**Everything is green.** 0 warnings; specification **44/44**, governance **170/170**, harness
**214/214**, TIA **197/201 in 9 m 16 s** with 4 skipped and 0 failing, no orphan portal process.

**The next action.** PROFINET device names close phase 6. Then phase 7, which is the big one:
`HardwareObject.PlugNew` and the rest of building a station — racks, modules, IO cards — where today
a device can be created from an order number and nothing can be done to it afterwards.

**Left running on the machine**: nothing.

---

### Subnets, and the same defect found a second time — 2026-09-05

**Sixty-three tools.** `GetSubnets` reads the wires of a project, `CreateSubnet` makes one from an
interface, `ConnectDeviceToSubnet` attaches an interface to one that exists. That is the second
slice of phase 6, and with it the network can be built rather than only read: an address, a subnet,
an IO system, a device on it.

**The subnet's network type is not a parameter, and that is a design decision worth keeping.**
`Node.CreateAndConnectToSubnet` creates the kind of subnet that node can join, so an Ethernet
interface makes an Ethernet subnet and a PROFIBUS card makes a PROFIBUS one. The alternative,
`SubnetComposition.Create`, takes a type identifier string nobody can produce without looking it up.
PROFIBUS therefore arrived with PROFINET rather than after it — the same thing that happened with
`CreateIoSystem`, for the same reason.

**Neither write rewires.** An interface already on a subnet is refused rather than moved, because
moving one is how a working network silently becomes a broken one. The single exception is
reconnecting an interface to the subnet it is already on, which changes nothing and therefore
succeeds: Openness throws for it, and a write that cannot be run twice is a write no retry can
recover.

**Then it was run, and the failure of the previous session had happened again in new types.**
`GetSubnets` read `Project.Subnets` and the topology reported an interface on
`PC-internes Subnetz_1` — a PC station's internal subnet, which belongs to the station and is not in
the project's composition. So one read tool printed a subnet the tool beside it swore did not exist,
and `ConnectDeviceToSubnet` would have answered "no subnet called that" while naming a list that
could never contain it.

**The fix is not a special case, it is one enumeration.** `SubnetLookup` is the project's
composition unioned with every subnet reachable from a device's interfaces, and **both the read and
the writes ask it**. What `GetSubnets` lists is what `ConnectDeviceToSubnet` can find, by
construction rather than by care. The pattern to remember: when a read tool and a write tool have to
agree on a set of names, they get one enumeration, not two that look alike.

**The test that caught it asserts exactly that agreement** — every subnet the topology names is a
subnet `GetSubnets` lists. It is the same shape as the test that caught the path defect yesterday,
and it is the shape worth repeating: two tools, one vocabulary, one assertion.

**A second test of mine was simply wrong**, which is worth writing down. It tried to prove that an
interface on one subnet cannot be moved to another by creating two PROFIBUS subnets from two cards,
and the second card resolved to the first one's node. The rule is now checked with the PLC and one
new subnet, which needs nothing the fixture does not already have.

**Everything is green.** 0 warnings; specification **44/44**, governance **170/170**, harness
**214/214** including the contract check against the built server, TIA **178/182 in 8 m 20 s** with
4 skipped and 0 failing, no orphan portal process.

**The next action.** The rest of phase 6: tag tables, tags and constants
(`PlcTagTableComposition.Create`, `PlcTagComposition.Create`) — exported today and impossible to
author — and PROFINET device names.

**Left running on the machine**: nothing.

---

### Phase 6 begun, and running it once found two older defects — 2026-09-05

**The goal changed today: cover everything TIA Portal can do.** `docs/ROADMAP.md` now carries phases
6 to 10 for that, with Workshop Mode moved to phase 11 — its number moved, its position did not.
The plan came from measuring rather than guessing: 59 tools against roughly 1,800 public types in
`Siemens.Engineering.dll`, checked by reflection.

**One thing in that plan is not achievable by extending this server, and it is worth knowing before
anyone promises it.** Reading a live value from a physical PLC cannot be done through Openness at
all: `OnlineProvider` offers `GoOnline`, `GoOffline`, `State` and the master-secret calls, and
nothing else. Watch and force tables are *offline* objects. That capability needs an OPC UA client
or an S7 communication library — a separate component, which is why it is phase 9 and not a tool.

**First slice of phase 6: `SetDeviceAddress`.** Sixty tools now. It takes the two names
`GetNetworkTopology` already prints, goes through `GuardedTool.Run` with a backup of the layout
first, and reads the address back afterwards instead of echoing it — TIA normalises some, and a
caller trusting the echo would download to an address the project does not have.

**Then it was run, and it failed on the first try for reasons that predated it.**

**`GetNetworkTopology` printed paths that nothing could resolve.** An Openness hardware station is
called `S7-1500/ET200MP-Station_3` — a name containing the path separator, and one TIA Portal's own
IDE never shows. The reader joined it into the path; the lookup deliberately ignores it, as its own
inherited comment says. The two had never agreed, and nobody noticed because until now nothing used
that output as input. The reader now drops a device name that contains the separator, because such a
name cannot be part of a separator-joined path — a fact about the encoding, not a heuristic.

**The path resolver silently discarded everything after the first name it recognised.**
`PLC_0/PROFINET-Schnittstelle_1` resolved to `PLC_0`: it returned **an object that was not the one
asked for**, which is worse than returning none, because nothing downstream can tell. Everything
below a CPU — its interfaces, its slots, its ports — was unreachable by path. `Descend` now follows
the remaining segments.

**Neither was found by reading.** Both were found by one test asserting one property: that the two
columns the read tool prints are enough to aim the write tool. Without it, `SetDeviceAddress` would
have been committed compiling, with its guard tested, and never once working against a hardware PLC.

**Everything is green.** 0 warnings; governance **170/170**, specification **44/44**, harness
**214/214**, TIA **165/169 in 7 m 32 s** with 4 skipped and 0 failing, no orphan process.

**An operational note that belongs in `INSTALL.md`.** The MCP server holds its TIA Portal open for
as long as the server lives, and `AssemblyInitialize` refuses to run the suite while any portal is
open — rightly, after a run once blocked for thirteen hours by attaching to somebody's session. So
**using the installed server and running the test suite are mutually exclusive**, and whoever
installs this and then tries to contribute will hit that without knowing why.

**The next action.** The rest of phase 6: creating and connecting subnets
(`Node.CreateAndConnectToSubnet`, `SubnetComposition.Create`), then tag tables and constants
(`PlcTagTableComposition.Create`, `PlcTagComposition.Create`) — exported today, and impossible to
author.

**Left running on the machine**: nothing.

---

### Phase 5b started — 2026-09-05

**The release artefact exists, runs from its own folder, and is documented.** Three of the phase's
deliverables are done and the blocking criterion is still untouched. On branch
`work/phase-5b-deployment`, uncommitted.

```
src/TiaMcpServer/Program.cs             mod  the refusal moved off the protocol channel
scripts/Test-Preconditions.ps1          new  what this machine has, and what to do about what it has not
scripts/New-Release.ps1                 new  builds, packs, hashes
INSTALL.md                              new  for somebody who has never seen this repository
.gitignore                              mod  release/ is published, not committed
```

**A defect on the exact path a first installation walks.** `Program.cs` reported the missing group
membership with `Console.WriteLine` — that is **stdout**, which under the stdio transport *is* the
JSON-RPC channel. The sentence did not arrive as a message; it arrived as a malformed frame, and the
host reported a protocol error instead of the reason. It is the first thing a new installation hits,
because Windows only grants the group's token at the next sign-in, so the most important message in
the system was the one guaranteed to be destroyed by the way it was sent. It now goes to stderr,
names the whole fix including the sign-out, and sets a non-zero exit code.

**The precondition check is PowerShell because it has to run before anything else exists.** Node,
.NET and TIA Portal are what it checks for, so it cannot be written in any of them. It reads and
changes nothing — no install, no group granted, no setting written — because half of those need a
decision from whoever is running it. `-Json` is what the dashboard's Guide view will read, so that
there is one implementation and two readers rather than a TypeScript copy that drifts.

It tests **the token this session holds**, not the group's member list. An account added an hour ago
and not signed out since fails, and reading the member list would report success while the server
refuses to start.

**Run, not assumed**: this machine passes all five. A bad `-TiaPortalLocation` gives `STOP`, the fix
sentence and exit 1; `PATH` without Node gives `WARN` and still reports the machine ready, which is
correct — the MCP server does not need Node. PLCSIM was exercised by pointing `PLCSIM_API_PATH`
at a path that is not there, which the check now honours the way the build does. **Two branches
could not be exercised here** because this machine meets them: the group absent, and .NET below 4.8.

**The artefact was verified by running it, not by listing it.** `New-Release.ps1` built
`tia-station-mcp-0.0.18.zip` (2.9 MB, SHA-256 published beside it), it was unzipped into a temporary
folder outside the repository, and the harness's own `mcpClient` and `toolContract` suites were
pointed at *that* executable through `TIA_MCP_SERVER`: **7/7**, listing its tools, reporting Study
mode and refusing a write for want of a policy. Openness is deliberately not in the artefact — it
belongs to the TIA Portal installation and is resolved from it at run time.

**INSTALL.md carried a wrong claim until it was checked.** It said connecting, opening a project and
compiling need no policy. `CompileSoftware` goes through `GuardedTool.Run` like every other write, so
step 3 of the smoke path is refused without `PLC_0` allowed — and the guide would have sent the
reader to look at the compiler. Everything else checkable was checked against the code: the six
command-line options and their defaults, the three logging levels, `.ap20`, `PLC_0`, and that the
example policy allows exactly what the smoke path needs.

**The Guide view is built and nobody has looked at it.** It renders `INSTALL.md` itself through
`react-markdown` and shows what this machine meets, from `/api/guide` and `/api/preconditions` —
both of which were queried against the running server and answered correctly. What is unverified is
how it *looks*: the Chrome extension was not connected and the dashboard has no component-render
tests, so the rendering is a claim. The user reviewed it and called it good.

**Deferred by the user, 2026-09-05: a pass over the dashboard's UI once the project is finished.**
Recorded here so it is not lost. The reasoning is sound — a design pass is worth doing when the set
of views has stopped changing, not while views are still being added.

**What is not verified**: the two host-configuration snippets, for Claude Code and Claude Desktop,
are written and not executed.

**Still open in this phase.** *A version the numbers can be attributed to*: the server does not
report its own version, and the harness records the executable's **path** rather than its version,
so two runs measured before and after a rebuild in the same folder are indistinguishable in the
store. Attributing a measurement to a build needs the server to say which build it is.

**The action that closes the phase**, and it needs a machine this session does not have: **install
from the artefact alone on a machine that has never built this project, following `INSTALL.md` and
nothing else** — connect, compile, download to PLCSIM, read a tag. A virtual machine counts. Until
that has been done once, the instructions are a guess.

**Left running on the machine**: nothing.

---

### F3 is closed, and closing it found a trap in the chain — 2026-09-05

**The audit trail now records what documentation a change was justified with**, which was audit
finding F3: the plan showed the citation to whoever confirmed the change and the trail kept no trace
of it. Getting there meant fixing something else first. On branch `work/audit-chain-version`,
uncommitted.

**The trail's own documentation promised something false, and believing it would have been
expensive.** It said a field appended to the end of the chained values would leave earlier entries
verifiable. It would not: the canonical form is a JSON array of *values*, so an eleventh value
changes the hash of every entry written with ten. Adding the citation naively would have made every
existing trail report as **edited after it was written** — the strongest alarm this system has — and
criterion 3 of the workshop gate fails on a broken chain, so a routine code change would have shut
the gate.

Measured rather than reasoned about: the harness verifier was run against the golden fixture with
ten values and with eleven, and only the ten matched. That mattered, because a first attempt to
reproduce it by hand in Python got the .NET escaping wrong and proved nothing either way.

**So the canonical form is versioned.** Each line records `v`, and verification picks the field list
for that version; a line written before versioning existed records none and is read as version 1.
`v` is not itself hashed and does not need to be — editing it makes the entry verify against the
wrong list and the hash stops matching, so it fails closed. A version this server does not know is
reported as *written by a newer one* rather than as a forgery, because those are different problems
for whoever reads the verdict.

**Both implementations, and a fixture that keeps them together.** The C# chain and the TypeScript
verifier the workshop gate uses are separate declarations in two languages;
`audit-chain-golden-v2.jsonl` was written by the server itself — hashes from the C# chain, bytes
from `System.Text.Json` — and is verified by the TypeScript side, with all three documentation
outcomes in it. The v1 fixture stays as the backward-compatibility test.

**The snapshot collision is fixed too**, the way the last session's note proposed. `SnapshotFileName`
moved to the portable assembly with its own tests, and `SnapshotReportBuilder.TryClaim` refuses a
second item on a path this run already wrote, reporting it in `Failed` with both names. File names
did not change, so existing snapshots still diff.

**Everything is green.** 0 warnings; governance **170/170** (118 at the start of the day),
specification **44/44**, harness **202/202**, dashboard **11/11**, TIA **160/164 in 5 m 54 s** with
4 skipped and 0 failing, no orphan process.

**What is left of the audit.** F1, F2, F3, F4, F6, F7 closed; F5 has its first half done and its
second still open — `SclBlockGenerator` and `SourceSnapshotExporter` still mix pure rules with
Openness calls. F8 to F12 are all low severity: a debt ledger that is not shrinking, a Node process
per write, the missing "retrieved content is data" marker, no linter on 14,572 lines of TypeScript,
and one commented-out property left in `Responses.cs:63`.

**The next action is phase 5b, deployment**, and it is a deliberate change of front. Everything
still open in the audit is low severity, and what this project cannot yet do is be installed by
anybody else. Its blocking criterion has never been attempted once: from the release artefact, on a
machine that has never built this project, following `INSTALL.md` and nothing else — connect,
compile, download to PLCSIM, read a tag.

**Left running on the machine**: nothing.

---

### F5, first half — 2026-09-05

**Thirty-three tests that could only run on a licensed machine now run anywhere**, and one of them
found a defect that nothing was failing over. Merged as PR #16.

```
src/TiaMcpServer.Portable/Siemens/ProjectPath.cs          new  one reading of a path, at last
src/TiaMcpServer.Portable/Siemens/NetworkTopologyWriter.cs mov  moved out of the licensed assembly
src/TiaMcpServer.Portable/Siemens/NetworkNodeInfo.cs      mov  what it writes
src/TiaMcpServer.Portable/Siemens/SnapshotReportBuilder.cs mov  moved out too
src/TiaMcpServer.Portable/Siemens/SnapshotResult.cs       mov  what it builds
tests/.../ProjectPathTests.cs                             new  20 tests
tests/.../NetworkTopologyWriterTests.cs                   new   6 tests
tests/.../SnapshotReportBuilderTests.cs                   new   7 tests
src/TiaMcpServer/Siemens/Portal{Blocks,Types,Documents,PathLookup,SoftwareContainer}.cs  mod  9 sites
tests/TiaMcpServer.Test/Test4Software.cs                  mod  6 tests through the real lookup
```

**The code had three readings of the same path, and nobody had noticed.** `Split('/')` keeping empty
segments in the software lookup; `Split('/', RemoveEmptyEntries)` in the device and group lookups;
`Contains("/")` with `LastIndexOf` and two `Substring` calls in the block, type and document
lookups. So `Device//PLC` was "not found" from one tool and the same as `Device/PLC` from another.
`ProjectPath` is now the only one, and it is forgiving about slashes and spaces on purpose: a
doubled slash is a typing artefact, and refusing it sends the caller to look at the project instead
of at the string.

**The defect it exposed, which was found by reading rather than by a failure.**
`GetBlock(software, "")` **returned a block**: the empty path became "the root group", the empty
name became a filter that matches everything, and `FirstOrDefault` handed back whichever block came
first — reported as the block that was asked for. Every write tool takes a path that way. An empty
path is now `InvalidParams`, which is what a missing argument is, and `Test4Software` asserts it
through the real lookup along with the forgiving half.

**The two classes that moved had no test at all.** `NetworkTopologyWriter` and
`SnapshotReportBuilder` reference no Openness type and never did; they lived in the assembly that
needs TIA Portal to build, so the only way to reach them was to run the whole Openness suite, and
nothing did. That is audit finding F5 in one sentence. The sorting that keeps a topology file from
producing phantom diffs is now asserted, as is the relative-path handling that lets two machines
compare snapshot reports.

**Everything is green.** 0 warnings; governance **151/151** (118 before this session),
specification **44/44**, TIA **160/164 in 7 m 03 s** with 4 skipped and 0 failing, no orphan process.

**Found and deliberately not fixed, because it is a decision rather than a correction.**
`SourceSnapshotExporter.MakeValidFileName` replaces every character that is invalid in a file name
with `_`, and `PrepareFile` deletes an existing file before writing. Two blocks whose names differ
only in those characters — TIA allows `"FC: v2"` and `"FC* v2"` — land on the same `FC__v2.scl`, and
the second silently overwrites the first **while the report says both were exported**. The docs on
`ResponseExportSnapshot` say a snapshot that does not describe the whole program is not a backup;
this makes one incomplete without saying so. Fixing it changes snapshot file names, which breaks the
diffs of every snapshot already taken, so it is the user's call.

**The next action.** The second half of F5: `SclBlockGenerator` and `SourceSnapshotExporter` still
mix pure rules — file names, extensions, which languages have no text representation — with the
Openness calls around them. Then F3, and F8 to F12. The other front is **phase 5b, deployment**.

**Left running on the machine**: nothing.

---

### McpServer.cs is split too — 2026-09-05

**2,176 lines against this repository's limit of 300; now 369, across ten files.** Same move as
`Portal`, made possible by the same thing: with no Openness type in this layer, splitting it was a
move of whole tools rather than a rearrangement of a tangle. On branch `work/mcpserver-split`,
uncommitted, on top of a `main` that already carries PR #14.

```
McpServer.cs            369   the connection, the session's state, the services the tools share
McpServerProject.cs     296   what is open, its tree, its snapshots and backups
McpServerDevices.cs     206   hardware and the software on it
McpServerBlocks.cs      430   reading and exporting blocks
McpServerTypes.cs       338   reading and exporting types
McpServerDocuments.cs   234   SIMATIC SD documents, and the .s7res check
McpServerSimulation.cs  194   reading PLCSIM Advanced
McpServerNetwork.cs     111   PROFINET topology and OPC UA interfaces
McpServerJobs.cs        107   polling a long operation
McpServerCell.cs         86   expanding a cell specification into SCL
McpServerWrites.cs     1176   everything that changes anything -- untouched
```

**`McpServerWrites.cs` was deliberately not touched, and it is the one file here whose boundary is
not about size.** A tool that changes anything calls `GuardedTool.Run`, names its target through
`ChangeTarget` and gets a test in `Test16GuardedWrites`; a write tool that forgets the guard passes
every other test in the suite. Keeping reads and writes in separate files means a new write tool
that lands anywhere else is a review finding on sight. Splitting that file by area would trade that
signal for shorter files, which is the wrong way round.

**`[McpServerToolType]` lives on one partial only.** It may appear once per class, and the SDK finds
the tools in the other nine files through it regardless of where they are written. Copying it into
each new file was the one thing that did not compile, and it failed loudly — CS0579 — rather than
quietly registering nothing.

**Checked rather than assumed.** 68 members before, the same 68 after, with an empty difference both
ways. **59 tools, and that count is not from reading the source**: the harness's `toolContract` test
starts the built server over stdio and asks it what tools it has, so the registration survived the
split in the only way that matters. Governance **118/118**, specification **44/44**, harness
**198/198**, TIA **154/158 in 7 m 31 s** with 4 skipped and 0 failing, no orphan process, 0 warnings.

**The next action.** Both oversized files are done, so the size rule in `CLAUDE.md` is met
everywhere it was being broken. What is left of the audit is **F5 and F6**, which were blocked on F2
and are now unblocked, and **F3 and F8 to F12**, which are smaller. The other open front is
**phase 5b, deployment** — the release artefact, the precondition check that fails closed, and
`INSTALL.md` followed from the top on a machine that has never built this project. That phase is
what turns this from something that runs here into something that can be handed over.

**Left running on the machine**: nothing.

---

### F2 is closed — 2026-09-05

**No Openness type crosses into `ModelContextProtocol/` any more.** Not a `using
Siemens.Engineering`, not a type named in a signature, not an engineering object reaching the layer
through a `var`. The finding that opened in the audit of 2026-09-02 and was half-closed on
2026-09-03 is finished. On branch `work/portal-dtos-types`, uncommitted.

```
types — the mirror of the blocks
  src/TiaMcpServer/Siemens/TypeDescription.cs   new  narrower than a block: a UDT has no language
  src/TiaMcpServer/Siemens/TypeDescriber.cs     new  its own class; the two share not one property

devices, software, projects and sessions
  src/TiaMcpServer/Siemens/ObjectDescription.cs new  one type for four things that read the same
  src/TiaMcpServer/Siemens/ObjectDescriber.cs   new  takes IEngineeringObject, the one place that fits

  src/TiaMcpServer/Siemens/Portal.cs            mod  GetType(s), ExportType(s), GetDevice(s),
                                                     GetDeviceItem, GetPlcSoftware, GetProjects,
                                                     GetSessions describe; the finders are private
  src/TiaMcpServer/ModelContextProtocol/McpServer.cs mod  the last nine translations, now two
  src/TiaMcpServer/ModelContextProtocol/Responses.cs mod  ResponseTypeInfo carries its path
  tests/.../Test2ProjectSession.cs, Test3Devices.cs, Test4Software.cs  mod  6 tests
```

**Everything is green.** Solution builds with **0 warnings**; governance **118/118**, specification
**44/44**, TIA **154/158 in 8 m 58 s** with 4 skipped and 0 failing, and no orphan portal afterwards.

**Two things worth keeping from how it went.** The type path walker was written as a copy of the
block one *after* that one was fixed, so it inherited the fix rather than the defect: the root
system group — "PLC data types" — is dropped, and
`GetType_ExistingPath_DescriptionCarriesItsFullPath` proves it on a path two groups deep. And the
one failure in the first full run was **the test, not the code**: `PLC_0` is a device *item* in that
project, not a device. Worth stating plainly, because a test that fails for its own reasons is the
one that teaches people to rerun until it passes.

**One judgement call to review rather than accept.** `ObjectDescription` is a single type for a
device, a device item, a PLC software and an open project, because what the portal reads about all
four is the same three values. Four identical classes would have been ceremony. The moment one of
them carries something the others cannot — a device's order number, say — it earns its own
description instead of a nullable property here that means nothing for the other three.

**And `Portal.cs` is split, in the same session and for the reason F2 had to come first.** It was
3,770 lines against this repository's own limit of 300; it is now **381**, across sixteen files by
responsibility:

```
Portal.cs                    381   the connection: attaching or starting, its state, disposing
PortalProject.cs             335   opening, retrieving, creating, saving, closing
PortalSession.cs             121   multiuser sessions
PortalDevices.cs             247   devices, device items, adding one, compiling hardware
PortalSoftware.cs            114   the PLC software and its compilation
PortalBlocks.cs              454   blocks
PortalTypes.cs               384   types
PortalDocuments.cs           407   SIMATIC SD documents (.s7dcl/.s7res)
PortalSourceCode.cs          116   WriteScl and the source snapshot
PortalSimulation.cs          209   PLCSIM Advanced
PortalNetwork.cs             144   PROFINET topology and the IO system
PortalOpcUa.cs                83   OPC UA server interfaces
PortalPathLookup.cs          291   resolving Group/Subgroup/Name
PortalSoftwareContainer.cs   146   a software path to its container
PortalRecursiveWalks.cs      110   the filtered hierarchy walks
PortalProjectTree.cs         242   the project tree
PortalSoftwareTree.cs        218   one software's tree
```

**A partial class rather than collaborating classes, deliberately.** All sixteen files work on the
same three fields — the portal, the project and the session — and their lifetime is why this class
exists: splitting that state across objects would multiply the places that can leave a zombie TIA
Portal holding the licence. `CLAUDE.md` allows either shape; this is the one that does not touch
state.

**Four files are still over 300** — blocks, documents, types, project. Splitting further would
separate an export method from its failure loop, which reads worse rather than better. The 300-line
rule is about classes; here the class is one and the unit of reading is the area.

**Nothing was lost, and that was checked rather than assumed**: the 117 members in `HEAD`'s
`Portal.cs` against the 129 now spread across `Portal*.cs` — the twelve extra being F2's `Find*`
methods — with an empty difference on the missing side. The `using` directives were pruned by the
compiler, not by eye: `IDE0005` is an error here, so the whole using block was copied into each new
file and the build was run in a loop until it stopped complaining. One `ICompilable` was pruned that
was needed; the next build caught it, which a visual review would not have.

**Verified against TIA Portal**: **154/158 in 7 m 53 s**, 4 skipped, 0 failing, no orphan process.

**The next action.** `McpServer.cs` is around 2,100 lines and is the same problem, now with the same
solution available: the MCP layer holds no Openness type any more, so `McpServerBlocks`,
`McpServerTypes`, `McpServerDevices`, `McpServerSimulation` and `McpServerJobs` are a move of whole
tools. `McpServerWrites.cs` shows the shape already, and the rule it enforces — a tool that changes
anything lives with the guarded writes — is worth keeping visible as the file it is. After that,
F5 and F6, which were waiting on F2.

**Left running on the machine**: nothing.

---

### 2026-09-05 — the first CI run, and it was right about both of us

**Continuous integration had never actually run until pull request #13 opened it.** The workflow was
written on 2026-09-02 and the note beside it said, honestly, that a hosted runner had not yet proved
anything. It has now, and it failed twice for two different reasons — neither of which any local
build or test run could have found.

**The harness job: seven tests that cannot run on a runner, failing instead of saying so.**
`mcpClient.test.ts` and `toolContract.test.ts` start the real `TiaMcpServer.exe`. A hosted runner
cannot build it — that is the same Openness-at-build-time constraint the safety job exists for — so
`resolveServerExecutable` threw inside their `before` hook, and the runner reported seven cancelled
tests and a red build. `serverExecutableAbsence` now asks the same question without throwing, and
both suites carry `{ skip: ... }` with the reason. On a machine that has built the solution they
still run: **198 of 198 here, 191 with the executable hidden, exit code 0 both ways.**

**The safety job: two style rules this machine's compiler does not enforce.** `IDE0040` on eleven
interface members, then `IDE0032` on `PlanId._value`. Both are errors here by policy —
`.editorconfig` sets `dotnet_style_require_accessibility_modifiers = always:error` and
`Directory.Build.props` sets `TreatWarningsAsErrors` — and neither fires locally, because
`AnalysisLevel` is `latest-all` and **the rule set is whatever the SDK in use happens to ship**. The
runner installs the newest 8.0.x; this machine has 8.0.405.

The interface members were given their modifiers. `IDE0032` was **suppressed with a justification
and a test**, which is the one case where suppressing beats complying: `PlanId` is a struct, so
`default(PlanId)` runs no constructor, and the auto property the analyzer offers would hand back a
null `Value` where the getter's `?? string.Empty` returns an identifier that matches nothing.
`PlanIdTests` now asserts that, so the suppression fails loudly if anyone accepts the offer.
Governance is **118/118**.

**A third round followed, and it is why the SDK is now pinned.** `CA2263` on
`HardwareContextTests`, wanting the generic `Assert.IsInstanceOfType<T>`. Three failures in one
afternoon, each a rule that exists on the runner and not on this machine, each found only by
pushing: `AnalysisLevel=latest-all` plus warnings-as-errors means **the rule set is whatever SDK the
runner happens to install**, and there is no way to enumerate it from here.

`global.json` now pins **8.0.405**, the SDK this machine already has, with `rollForward: disable`,
and `setup-dotnet` takes its version from that file instead of `8.0.x`. Both sides compile with the
same Roslyn, so a build that is green here is green there. Raising the floor becomes a deliberate
commit to `global.json` — validated locally, where the findings can be fixed in one pass, rather
than discovered one push at a time. **Taken on 2026-09-05, on the user's decision**, with the cost
stated: new analyzer rules no longer arrive on their own.

The three fixes stay regardless of the pin, because all three were improvements: explicit
accessibility on interface members, a justified suppression defended by a test, and the generic
assertion overload.

---

### Where the work stopped — 2026-09-03, end of session

**The second half of F2 is under way: `PlcBlock` no longer leaves the portal layer, and
`ModelContextProtocol/` no longer contains a single `using Siemens.Engineering`.** Everything is in
the working tree and nothing is committed; the branch is `work/portable-split-and-audit`, whose
twelve earlier commits are pushed and ahead of `main`.

```
the block descriptions
  src/TiaMcpServer/Siemens/BlockDescription.cs        new  what a block is, once it is detached
  src/TiaMcpServer/Siemens/BlockGroupDescription.cs   new  a group and everything under it
  src/TiaMcpServer/Siemens/ObjectAttribute.cs         new  one attribute, read rather than referenced
  src/TiaMcpServer/Siemens/BlockDescriber.cs          new  the translation, in the layer that may do it
  src/TiaMcpServer/Siemens/EngineeringAttributeReader.cs new  moved down from Helper.cs
  src/TiaMcpServer/IsExternalInit.cs                  new  so a DTO can be immutable on net48

the option that was an Openness enum in the MCP layer
  src/TiaMcpServer/Siemens/ImportDocumentOption.cs    new  string to ImportDocumentOptions, with the aliases
  tests/TiaMcpServer.Test/Test23ImportOptions.cs      new  8 cases, one of them the refusal

the layers themselves
  src/TiaMcpServer/Siemens/Portal.cs                  mod  GetBlock, GetBlocks, GetBlockHierarchy,
                                                           ExportBlock(s), ImportBlocksFromDocuments
                                                           all return descriptions; the finders are private
  src/TiaMcpServer/ModelContextProtocol/McpServer.cs  mod  eight copies of the same translation, now one
  src/TiaMcpServer/ModelContextProtocol/McpServerWrites.cs mod  passes the option as a word, maps PortalException
  src/TiaMcpServer/ModelContextProtocol/Responses.cs  mod  ObjectAttribute, BlockGroupDescription, Path
  src/TiaMcpServer/ModelContextProtocol/Helper.cs     del  its two methods now live in the portal layer
  src/TiaMcpServer/ModelContextProtocol/Types.cs      del  Attribute shadowed System.Attribute; gone
  tests/TiaMcpServer.Test/Test4Software.cs            mod  4 tests on what a description must carry
```

**Everything is green.** Solution builds with **0 warnings**; governance **113/113**, specification
**44/44**, TIA **148/152 in 6 m 08 s** with 4 skipped and 0 failing, and no orphan portal process
afterwards — the process list was checked, not assumed.

**A new test found a real defect rather than confirming the refactor.**
`GetBlock("1_Tests/FC_Block_1")` described that block with the path
`Program blocks/1_Tests/FC_Block_1`, which no tool accepts as input: the inherited group walker
tests the *original* group for `PlcBlockSystemGroup` instead of the one it has climbed to, so it
never stops below the root. The suggestions that `ExportBlock` offers on a not-found path came from
that same call, so every "Did you mean" it has ever printed was unusable. `GetBlockPath` now walks
with `GetUserBlockGroupPath` and stops at the system group. `GetPlcBlockGroupPath` was deliberately
left as it is: it lays out the directories of a preserve-path export, where the extra folder is
harmless and changing it would move every file an existing snapshot already wrote.

**A test that passes by not running is worse than one that fails.** The first version of
`Test23ImportOptions` named `ImportDocumentOptions` in a `[DataRow]` and in a method signature.
VSTest reads that metadata while discovering tests, before `AssemblyInitialize` has resolved
Openness, so the whole class was skipped with a message in the log and a green summary. The options
travel through those tests as strings now.

**The next action, exactly.** The same treatment for what is left, in this order, one Portal method
at a time with its `Test<Area>` case: **types** (`GetType`, `GetTypes`, `ExportType`, `ExportTypes`
— the mirror image of the blocks, so `TypeDescription` and a `TypeDescriber` alongside the ones
written today), then **devices** (`GetDevice`, `GetDeviceItem`, `GetDevices`), then
**project and session** (`GetProjects`, `GetSessions`, `GetPlcSoftware`). Those nine methods still
hand Openness objects to `McpServer.cs`, which reads them through
`EngineeringAttributeReader.Read` — the reference is gone from the `using` list but the objects
still cross, and F2 is not closed until they do not.

**Left running on the machine at the end of the session**: nothing.

---

### Where the work stopped — 2026-09-02, end of session

**Everything below is in the working tree and nothing is committed.** `main` is at `83918a1` and the
tree has not been staged. Twenty-one paths, in three groups that could be three commits:

```
knowledge layer, stage 3 and the extraction repair
  harness/knowledge-eval/questions.json          new   34 answerable + 20 unanswerable
  harness/src/knowledge/retrievalGate.ts         new   the judging, pure and testable
  harness/src/knowledge/retrievalReport.ts       new   npm run knowledge:gate
  harness/src/knowledge/pageText.ts              new   the control-character repair
  harness/test/retrievalGate.test.ts             new   13 tests
  harness/test/pageText.test.ts                  new   10 tests
  harness/src/knowledge/pdfPages.ts              mod   applies the repair on extraction
  harness/package.json                           mod   knowledge:gate script
  docs/KNOWLEDGE-LAYER.md                        mod   stage 3 marked done

audit finding F1 — the data race
  src/TiaMcpServer/Governance/ChangePlanStore.cs  mod  one lock, and why not a concurrent collection
  src/TiaMcpServer/Governance/JsonlAuditTrail.cs  mod  appends serialised; VerifyChain tightened
  tests/.../ConcurrentWriteTests.cs               new  5 tests; all 5 fail without the locks

audit findings F7 and F4 — CI, the hash chain, and the gate that reads it
  .github/workflows/ci.yml                        new  208 tests on every push
  src/TiaMcpServer/Governance/AuditChain.cs       new  hashing, canonical form
  src/TiaMcpServer/Governance/AuditChainReport.cs new  what a check found
  tests/.../AuditChainTests.cs                    new  10 tests, each tampers then checks
  harness/src/auditChain.ts                       new  the same chain, verified in TypeScript
  harness/test/auditChain.test.ts                 new  14 tests against fixtures .NET wrote
  harness/test/assets/audit-chain-golden.jsonl    new  a chained trail, from System.Text.Json
  harness/test/assets/audit-chain-escaping.json   new  the escaping vector, same provenance
  harness/src/auditTrail.ts                       mod  readAuditChain
  harness/src/gateEvidence.ts                     mod  the chain is gathered with the entries
  harness/src/gate.ts                             mod  criterion 3 fails on a broken chain
  harness/test/gate.test.ts                       mod  2 tests: broken chain, unattested history

audit finding F2, first half — the assembly split
  src/TiaMcpServer.Portable/**                    new  everything that never touches Openness
  src/TiaMcpServer/TiaMcpServer.csproj            mod  references it; the four folders left
  tests/*.Test/*.csproj                           mod  they reference Portable, not TiaMcpServer
  .github/workflows/ci.yml                        mod  a third job: 149 safety tests, no TIA
  CLAUDE.md, README.md, docs/ROADMAP.md           mod  the paths and the dependency rule

audit of 2026-09-02 - eight fixes, one finding left open
  src/TiaMcpServer.Portable/Siemens/NameFilter.cs  new  a caller's regex, bounded and validated
  tests/.../NameFilterTests.cs                     new  4 tests, one runs (a+)+$ and demands it end
  src/TiaMcpServer.Portable/Governance/GuardedWrite.cs  mod  a Study-mode audit failure is reported
  src/TiaMcpServer.Portable/Governance/TargetPattern.cs mod  anchored exactly
  src/TiaMcpServer.Portable/Knowledge/HarnessHardwareLookup.cs mod  the timeout now bounds a hang
  src/TiaMcpServer/Siemens/Portal.cs               mod  7 regex sites through NameFilter
  src/TiaMcpServer/ModelContextProtocol/McpServerWrites.cs mod  3 empty catches, now logged
  tests/.../GuardedWriteTests.cs, WritePolicyTests.cs, HarnessHardwareLookupTests.cs  mod  4 tests
  harness/src/knowledge/pdfPages.ts                mod  destroys the loading task, not the document
  harness/package.json, package-lock.json          mod  pdfjs 6.3.289, and npm audit fix
  src/TiaMcpServer/TiaMcpServer.csproj             mod  off the previews; the CVE pinned

docs/STATUS.md                                    mod  this file
```

**Everything is green.** Solution builds with **0 warnings**; governance **113/113** and
specification **44/44**, none skipped; the TIA suite **136/140 in 5 m 56 s**, 4 skipped and 0
failing, with no orphan portal process afterwards; harness **198/198**; dashboard **11/11** plus a
clean `vite build`; both typechecks clean. **Zero known vulnerabilities** in NuGet and npm, where
there were four this morning.

**The TIA suite was run after the audit changed `Portal.cs`, and it exercises the change rather than
merely surviving it.** `GetBlocks_Regex_ReturnsMatchingBlocks` runs `^F.+` and the empty filter
against a real project, and `GetBlocks_RegexMatchingNothing_ReturnsEmptyList` runs `^NoSuchBlockName$`
— so `NameFilter` is proved on the matching path, the non-matching path and the match-everything
path, through Openness. What no test covers is the single-block lookup with regex characters in the
name; that path is compiled and reasoned about, not exercised.

The retrieval gate reports 91% precision over n=34 and 95%
abstention over n=20, and the workshop gate reports 4 of 5 criteria met —
criterion 5, the in-person review, is the one left.

**The next action, exactly.** The second half of **F2**: Openness types still cross into the MCP
layer. `Portal` returns `PlcBlock`, `PlcType`, `Device`, `PlcSoftware`, `PlcBlockGroup` and
`ProjectBase` from about fifteen public methods, and `McpServer.cs` reads their properties at
roughly forty sites, so `ModelContextProtocol/` keeps four `using Siemens.Engineering` that
`CLAUDE.md` forbids. Removing them means giving those methods DTO return types — the translation
`Helper.cs` already does, moved to where it belongs. **Attack it one Portal method at a time**, each
with its `Test<Area>` case, rather than as one change: this is inherited code, and the suite that
would catch a mistake takes ten minutes and needs the licensed machine in front of you.

**F4 and the first half of F2 are closed** as of this session. F5 and F6 depend on what is left of
F2; F3 and F8 to F12 are smaller.

**Left running on the machine at the end of the session**: nothing. The TIA suite closed its portal,
and the process list was checked rather than assumed.

---

**2026-09-02, evening — a full audit of the repository. Eight things fixed, and the worst of them
was a comment that promised something the code did not do.**

**The finding that matters most is in the governance layer, which is otherwise the best code here.**
`CLAUDE.md` says a failed audit write refuses the action in Workshop Mode and, in Study Mode,
proceeds *and reports* — "either way it is visible". The Study-Mode `catch` was **empty**, under a
comment claiming the failure was "reported through the outcome". Nothing reported it. Entries could
go missing from the trail that the workshop gate reads to decide whether a machine may be switched
on, and criterion 2 counts silent failures it could not see. The mechanism to fix it was already
written and unused: `ChangeOutcome.Applied` takes a `detail` nobody passed. `Record` now returns the
reason instead of swallowing it, and all four paths carry it; on the throwing path it rides in
`Exception.Data`. **The existing test passed with and without the bug** — it asserted only that the
write still ran — which is why two new ones name the rule directly.

**The timeout on the hardware lookup did not bound the failure it was written for.**
`StandardOutput.ReadToEnd()` returns only when the child closes the pipe, so a Node process that
started and then hung never reached the `WaitForExit` below it, and the write tool that asked for a
citation waited for ever. Both pipes are now drained asynchronously. Proved by mutation: with the old
code the new test does not finish and VSTest aborts a blocked test host.

**A caller's regular expression could freeze the whole server.** Seven sites compiled `regexName`
with no match timeout, inside the Openness gate — so `(a+)+$` does not slow a listing down, it stops
every other tool in the process from reaching TIA Portal, silently. Three of those sites also caught
`Exception` and *skipped the item*, returning a short list that looked complete; two returned `null`,
which reads as "no such block". `NameFilter` validates, compiles with one second of patience, and
refuses with `InvalidParams` — which is what a mistyped bracket is.

**The whitelist matched a string it was never shown.** `TargetPattern` anchored with `^`/`$`, and in
.NET `$` also matches before a trailing newline. No escalation was found — allow and deny behave the
same way — but exactness is the whole product here. Now `\A` and `\z`.

**Four vulnerabilities, now none.** `Microsoft.Bcl.Memory 9.0.5` (GHSA-73j8-2gch-69rq, CVSS 7.5,
denial of service) arrives through the MCP SDK and is pinned to 10.0.11 until that SDK is upgraded.
`pdfjs-dist` carried arbitrary JavaScript execution on opening a malicious PDF, which is precisely
what the knowledge layer ingests; it went to 6.3.289 and **the extraction is byte-identical across
all three manuals**, so the index needs no rebuild. That upgrade also exposed a real leak:
`PDFDocumentProxy.destroy` was removed in pdfjs 6, and destroying the loading task is what releases
the worker. `fast-uri` and `qs` were fixed by `npm audit fix`.

**Two production libraries were running on .NET 10 previews** — `Microsoft.Extensions.Hosting` and
`System.Text.Json` — with 10.0.11 stable available and `net48`-compatible, checked in the `.nuspec`
before the change.

**And the one deliberately left open.** `Portal.cs` is 3558 lines and `McpServer.cs` 2346, against
the repository's own limit of 300. That is the same problem as the second half of F2 — Openness
types cross into the MCP layer because `Portal` hands them over — and breaking it apart in an audit
would trade a known, contained problem for an unknown one. It is the first recommendation instead.

**What must not be updated**: `Siemens.Collaboration.Net.TiaPortal.Packages.Openness` offers 21.0,
which is for TIA Portal V21. This project targets V20. Here "the latest version" is the wrong answer.

**Verified against TIA Portal afterwards**: 136/140, 4 skipped, 0 failing, 5 m 56 s, no orphan
process — the same result as before the audit, from a suite that really does drive the changed
filter code.

The full report is an artifact rather than a repository document, for the same reason the August one
was: it is a point-in-time review, not a living rule. What became a rule is in the code and its tests.

---

**2026-09-02, later — the safety rules now run on continuous integration, and the first half of F2
is what put them there.**

`TiaMcpServer.Portable` is a new assembly holding everything in the server that never touches TIA
Portal: `Governance/`, `Knowledge/`, `Spec/`, `Jobs/`, the error model, `GuardedTool`,
`ChangeTarget`, `OpennessGate`, `OpennessLease` and `SimulationTagValueParser`. Both test projects
reference it and no longer reference `TiaMcpServer`. **Governance 105/105 and specification 44/44 —
149 tests — build and run against an assembly whose dependency graph contains the word "Siemens"
zero times**, which was checked rather than assumed: `project.assets.json` and the output folder
were both searched.

**The audit's own claim about F2 was too small, and so was this document's.** Moving only
`Governance/` and `Knowledge/` would have left `JobStoreTests`, `OpennessGateTests`,
`GuardedToolTests` and the whole of `Spec.Test` behind — 53 of the 149 — because they cover files
that would have stayed in the assembly that needs a licence to compile. Every one of those files
turned out to be free of Openness too; `JobStore` only mentions it in a comment. So the cut is
wider, and it is still clean.

**Two analyzer findings were fixed rather than suppressed**, because the new project has no debt
ledger and is not going to grow one. `PortalErrorCode` and `PortalException` came from upstream
with no XML doc and now have it, including why the standard exception constructors are deliberately
absent: they would build a failure with no error code, and the default value of that enum is
`NotFound`, so a caller that forgot the code would report every failure as a missing item.
`SclTemplateExpander` held no instance state and is now static, which removed a pointless `new` at
sixteen call sites.

**What the CI job cannot prove from here.** It has not run: the only machine available has TIA
Portal installed, so "builds without TIA Portal" is shown structurally — no Siemens package in the
graph, no Siemens assembly in the output — and the first push is what proves it end to end. The job
is deliberately two `dotnet test` invocations rather than `dotnet build TiaMcpServer.sln`, which
would fail on the resolver, correctly.

**The rule that keeps it true is in `CLAUDE.md`**, because nothing enforces it: pointing the test
projects back at `TiaMcpServer` would break no build and would silently take 149 safety tests off
continuous integration.

---

**2026-09-02 — F4 is finished. The workshop gate now verifies the hash chain it used to ignore, and
the hard part was not the hashing.**

Criterion 3 read the audit trail and checked that every recorded backup was still on disk. It never
looked at the hashes the server chains the trail with, so **a trail with an entry rewritten, or one
removed, reported MET**. The chain made tampering detectable in August; this is what detects it.

`harness/src/auditChain.ts` recomputes what `JsonlAuditTrail` wrote: sequence, `prev`, SHA-256 over
the canonical JSON array of
`[seq, prev, timestamp, planId, mode, tool, target, value, backupPath, origin, outcome, detail]`.
`readAuditChain` reads the file, `gatherEvidence` gathers the verdict beside the entries, and
criterion 3 fails on a broken chain. The gate that says shut in a terminal and the one in the
browser share that gathering, so they cannot disagree.

**The hard part was that `JSON.stringify` and `System.Text.Json` do not produce the same bytes**,
and the hash is taken over bytes. The .NET default encoder escapes `<`, `>`, `&`, `'`, `"`, `+` and
a backtick, escapes every non-ASCII character, and writes its hexadecimal in upper case; JavaScript
escapes almost none of that. **Every entry ever written carries a plus sign** — it is the `+` of the
timestamp's UTC offset — so the obvious implementation would have reported line 1 of every trail in
existence as a forgery.

**That was measured, not reasoned about.** Every code point from U+0000 to U+00FF was serialised
through `System.Text.Json.dll` in `src/TiaMcpServer/bin/Debug/net48/` — the assembly the server
itself is built against, loaded into PowerShell — and the escaping was read off the result. The two
fixtures under `harness/test/assets/` were produced the same way and are committed as .NET wrote
them: the tests assert against bytes from the other side of the boundary, not against what the
TypeScript happens to produce.

**14 tests on the TypeScript side and 10 on the C#, and they were checked by breaking the code.**
Making the escaping match `JSON.stringify` fails 11 of the 14; removing the stripped-chain guard
fails the two tests that name it, in both languages; making criterion 3 ignore the chain again fails
exactly the gate test that names it. Every mutation was reverted and the suites re-run green:
harness **198/198**, governance **105/105**, both typechecks clean, solution **0 warnings**.

**The harness found a hole in the C# verifier, and the C# verifier was tightened to match.**
`JsonlAuditTrail.VerifyChain` used to skip any line with no `hash` field wherever it sat and count
it as history from before chaining, so the cheapest forgery of all was to edit an entry and then
delete its chain fields. **Unattested history can only be a prefix of the file** — chaining was
switched on once, and everything written afterwards carries it — so both verifiers now refuse a line
with no chain fields once the chain has begun, in the same words.

**How big the hole actually was, measured rather than asserted.** The mutation test says it
precisely, and the first version of this entry overstated it. Stripping an entry *in the middle* was
caught even by the old code, but by accident and with the wrong diagnosis: the **next** entry was
reported as removed or inserted, because its sequence no longer followed, which sends a person to
the one line that is genuine. Stripping the **last** entry was missed outright — nothing follows it
to leave a gap, and the trail reported intact. There is now a test for each, on both sides.

Writing the second verifier is what found this. Neither implementation checks the other by accident:
they were built from the same specification in different languages, and the disagreement was the
whole value.

**What it says about the real trail today**: 386 recorded backups all present, the chain intact over
**0** entries, and **8206** earlier entries that predate chaining and are not attested. That is
honest and it is also nearly empty: the server has not written a line since chaining shipped, so
nothing is attested yet. The first real run changes that.

---

**2026-08-29, late — an external audit was run over the whole repository, and its first finding was
a real data race on the write path. It is fixed, and the fix is proved.**

The audit raised twelve findings. The one that mattered was **F1**: `ChangePlanStore` held its
pending plans in a plain `Dictionary` with no lock, and `JsonlAuditTrail` appended with no lock,
while both are singletons reached from two threads:

```
StartAsJob -> JobStore.Start -> Task.Run(work)     thread pool
   -> GuardedWrite.Propose -> _plans.Add(...)
ApplyChange                                        protocol thread
   -> GuardedWrite.Confirm -> _plans.Take(id)
```

**This was not theoretical, and the proof is the point.** Five concurrency tests were written, the
locks were then removed, and the suite was run again: **all five failed, none passed.** Two of the
failures say exactly what was at stake:

- `Add` threw `ArgumentException: destination array is not long enough` from inside
  `Dictionary.Resize` — the dictionary corrupting its own storage rather than failing cleanly. In
  the server that is a hang, holding the TIA Portal licence.
- `Take` handed **the same plan to more than one thread on 7 of 200 rounds**. In production that is
  one human approval executing an approved change twice.

**A lock, not a concurrent collection**, and the reason is in the class doc: `Take` is a lookup, a
removal and an expiry check that have to happen together, and `Pending` has to describe one moment.
A `ConcurrentDictionary` makes each operation atomic and leaves both of those compound operations
racy. Nothing runs while the lock is held — `Take` hands the work out and it is executed outside, so
a slow compile never blocks another thread.

**Green**: solution builds with **0 warnings**, governance tests **95/95** (90 before, 5 new), none
skipped.

**The other findings, in the order they should be taken.** F7 continuous integration (327 of 453
tests need no TIA Portal and nothing runs them automatically today), F4 hash-chaining the audit
trail so tampering is detectable rather than merely discouraged, F2 the four `using
Siemens.Engineering` in the MCP layer that `CLAUDE.md` forbids, then F5 and F6, which depend on F2.
F3, F8 to F12 are smaller. The full report is an artifact rather than a repository document, because
it is a point-in-time review and not a living rule.

**F7 is done, and building it corrected the audit's own arithmetic.** `.github/workflows/ci.yml`
runs the harness and the dashboard on every push: typechecks, **193 tests**, and the dashboard bundle
— because a dashboard that type-checks and then fails to bundle is broken for everyone but the person
running the dev server. Both jobs were executed locally, step for step, before the file was written.

The audit claimed 327 tests could run on a hosted runner. **That was wrong, and the reason matters.**
`TiaMcpServer.csproj` references the Openness resolver, which locates `Siemens.Engineering.dll` from
an installed TIA Portal at *build* time, and both C# test projects reference that assembly. So the
139 governance and spec tests need no TIA Portal to **run** — that separation is real and holds — but
they cannot be **built** without one.

**Which weakens a stated safety property.** `CLAUDE.md` says a safety rule that can only be checked
on a licensed machine is a rule that stops being checked, and that is the situation today in
practice. It is fixable: `Governance/` and `Knowledge/` contain **no `using Siemens.Engineering` at
all**, and `PortalException` is a plain exception. Extracting them into an assembly that does not
reference the resolver would put every safety rule in the repository onto a hosted runner. That is
now the strongest argument for doing F2.

The workflow does not declare a self-hosted Windows job. A job whose runner does not exist queues
forever and reports nothing, which is worse than a gap that says what it is.

**F4 — the audit trail is now chained, and tampering is detectable.** Every line carries a sequence
number, the hash of the previous line, and its own SHA-256 over both plus its ten values. Editing an
entry breaks its own hash; removing one leaves a gap in the sequence; cutting and re-joining the file
breaks the back-pointer. Eight tests, and **each one tampers first and checks second** — a chain that
has never been shown to catch a forgery is decoration.

Two decisions worth recording:

- **The hash is taken over a canonical JSON array, not over the line's text.** Two serialisers can
  order keys differently and produce different bytes for the same record, which would report
  tampering that never happened — the worst possible failure for a check whose only value is that
  people believe it.
- **It detects, it does not prevent**, and it does not stop somebody who recomputes the whole chain.
  That needs a key this machine does not have and a place to keep it that is not this machine. The
  class says so rather than implying more.

**Run against the real trail**: 8 206 existing entries, appended to and verified —
*"chain intact over 1 entry; 8 206 earlier entries predate chaining and are not attested."* History
is reported as unattested rather than rewritten to look verified, and every existing reader still
parses the lines.

**Green**: solution **0 warnings**, governance **103/103** (95 before, 8 new), none skipped.

**Next action.** F4 has a second half: the workshop gate reads the trail in TypeScript, so criterion
3 still reports MET on a file whose chain is broken. Verifying the chain in `harness/src/auditTrail.ts`
and folding it into that criterion is what turns *detectable* into *detected*. After that, F2 — which
now carries the argument above as well as its own.

**2026-08-29, night — the retrieval gate is built, it opened, and it caught a defect in stage 1 on
the way.**

The brief says *do not proceed past this stage without it*, so this was the next thing after stage 2.
Fifty questions, two metrics, two thresholds fixed **before anything was measured**.

```
MET      citation precision: 90% of n=30, 70% required
MET      correct abstention: 95% of n=20, 90% required
```

**The thresholds were written in the cold**, the way `RequiredCompleteRuns` was: 70% precision, 90%
abstention. Abstention is the harder of the two on purpose — the brief says staying silent well is
what makes a retriever trustworthy — and a test asserts that ordering, so it cannot be inverted by a
diff. Both must be met, with no averaging between them.

**The ground truth comes from the documents, not from the retriever.** Pages were sampled across the
three manuals and read; the questions were written from that text without the search ever being
consulted, because authoring them by asking the index would approve it by construction. The runner
re-checks every recorded page and phrase against the corpus before scoring, and **refuses to report a
rate** if any has drifted.

**The one abstention failure is worth naming.** Asked about a **UR20** — right manufacturer, a robot
the indexed manual does not cover — it quoted the UR5e manual instead of staying silent. Brand-level
near misses are the residual weakness, and they are the class most likely to mislead somebody who
trusts the name on the citation. The three precision misses are all table-heavy pages: a C4000 pin
assignment and two DSBC ordering tables.

**The defect, and it is a real one.** Writing the ground truth turned up something no query can work
around: **PDF extraction leaves control characters inside tokens.** `EN ISO 13855` is stored as
`EN ISO 13855`, `IEC 61496-1` as `IEC 61496D1`. Measured: **1 626 occurrences on 165 of
538 pages**, all of it in C4000 (1 229) and DSBC (397); the UR5e manual has none.

That corrupts precisely what the lexical half of the search was built for. The stage 1 note justifies
the trigram vector by its ability to match `6ES7214-1AG40` against `6ES7 214-1AG40-0XB0` — and a
standard number split by a control character defeats BM25 tokenisation and trigrams alike. **An exact
technical reference into those two documents cannot match today.** It is a **stage 1 ingestion
defect**, it is written down rather than quietly fixed, and the 90% above was measured with it
present — so the number is honest and probably pessimistic.

**Green**: harness **172/172** (159 before, 13 new), typecheck clean. The server and the dashboard are
untouched by this stage.

**Then the control characters were fixed, and the fix exposed a hole in the questions.**

`repairPageText` runs on every page as it leaves the extractor. A control character **between two
digits is removed** — there it is splitting one number — and anywhere else it becomes a space, where
it stands in for a separator and joining the words would manufacture a token the document does not
contain. The rule is read off this corpus rather than derived from the PDF specification, and each of
its ten tests is one of the cases it was read off.

**It does not guess, deliberately.** The same `U+0002` stands for a space in `VDMA 24562` and for a
hyphen in `NF E 49-003.1`. Putting the hyphen back would be authoring text into a corpus whose entire
value is that it is quoted verbatim, so the hyphen stays lost and the reference becomes findable,
which is the half that can be had honestly. The leftover `IEC 61496D1` — a `D` where a hyphen belongs
— is the same class of fault and is left alone for the same reason.

Index rebuilt from the three PDFs: **0 control characters over 538 pages**, and `EN ISO 13855` is one
token again.

**And then the gate reported exactly the same two numbers, 90% and 95%.** A repair of 1 626
corruptions that moves no metric is a fact about the *questions*, not about the repair: not one of
the fifty depended on an exact standard number — the very thing the trigram vector exists for. Four
bare-reference questions were added and checked against the index as it was before the repair:

| question | before | after |
|---|---|---|
| `EN ISO 13855` | UR5e p84, C4000 p72, C4000 p10 | **C4000 p40** |
| `EN ISO 13857` | UR5e p84, C4000 p72 | **C4000 p40** |
| `IEC 61508` | **not found** | **C4000 p72** |
| `VDMA 24562` | **not found** | **DSBC p2** |

Four misses became four hits:

```
MET      citation precision: 91% of n=34, 70% required
MET      correct abstention: 95% of n=20, 90% required
```

**Green after the repair**: harness **182/182** (172 before, 10 new), typecheck clean.

**Next action.** Stages 0, 2b, 4 and 5 of the knowledge layer are unauthorised and stage 3 no longer
blocks them. Otherwise: the API budget is roughly €3.5 and only Haiku 4.5 fits
a publishable model sample; phase 5b is deployment; and criterion 5, the review with the teacher, is
still the only thing between this project and an answered workshop gate.

**2026-08-29, later — stage 2 of the knowledge layer is built: a change plan now cites the manual.**

Authorised this session and done. `GuardedWrite.Propose` asks the documentation index about a change
before it makes the plan, and the plan carries what came back — verbatim excerpts with document,
version and page, or an honest silence.

**Where the citation is attached is the whole safety argument.** Not in each write tool, where a
citation would be attached at sixteen call sites and forgotten at fifteen, but inside the one
execution path every write already passes through. A new write tool gets cited context by existing.

**Crossing the language boundary, and why it is a subprocess.** The index and its ranking are
TypeScript in `harness/src/knowledge/`; the plan is C#. `HarnessHardwareLookup` runs the harness
lookup that was already there and reads its JSON. The alternative — reimplementing BM25 and the
trigram vector in C# — would create two rankings that have to agree, and two rankings that have to
agree eventually do not. The cost is that Node becomes an **optional** dependency of the server.

**A failed lookup can never stop a write, and that has its own test.** Missing Node, missing index,
unreadable answer, timeout at 15 s: every one produces `Unavailable` carrying the reason, and the
change proceeds uncited. `HardwareContextOutcome` keeps `NotFound` and `Unavailable` apart on
purpose — the first says something about the corpus, the second about this machine, and one
sentence for both would let a broken lookup pass for a documented silence.

**A refused change is never looked up.** It is not going to happen, so its plan says the lookup never
ran rather than showing an empty result that reads like a silence.

**Measured, not assumed: one lookup costs 298 ms**, so a write phase whose mean was 2.28 s grows by
roughly 13%, and an iteration of 18.2 s by under 2%. **The phase timings published above are from
before this change and are not comparable with what the next run will record.**

**The honest limitation, and it is a large one.** The corpus is a UR5e manual, a SICK C4000 and a
Festo cylinder. The harness's own specifications write SCL to block paths, so for *those* changes the
index will almost always answer not-found — correctly. The S7-1200 system manual is the document that
would make these plans cite something, and Siemens still answers 403 without a login. The machinery
is built and verified end to end; what it has to talk about is missing.

**Verified by running it, not by compiling it.** `HarnessHardwareLookupTests` spawns the real Node
process against the real index: one question the corpus covers comes back cited with a page, and
*"what is the capital of France"* comes back not-found through the process boundary. It reports
**inconclusive** rather than failing on a machine with no Node or no index, so the governance suite
still runs anywhere.

**One rule was consciously not applied, and it is written down rather than hidden.** `GuardedWrite`
now takes five constructor parameters against the repository's limit of four. A parameter object
would move the same five arguments one level out and add a class that means nothing on its own; the
five are distinct interface types, so a wrong order does not compile, which is the hazard the limit
exists for. The reasoning is in the constructor's own doc comment.

**Green**: solution builds with **0 warnings**, governance tests **90/90** (67 before, 23 new), and
none skipped — the two real-lookup tests ran. Harness 159/159 and the dashboard are untouched.

**Next action.** Stage 2b, 0, 3, 4 and 5 of the knowledge layer are still unauthorised, and stage 3
— the retrieval gate, fifty questions with the correct page known in advance — is marked *do not
proceed past this without it*. Otherwise: the API budget is roughly €3.5 and only Haiku 4.5 fits a
publishable model sample; phase 5b is deployment; and criterion 5, the review with the teacher, is
the only thing between this project and an answered gate.

**2026-08-29 — the gate was reading two experiments as one, and it was the last place that did.**

The session began by going to recover criterion 2, which this document said the interrupted Sonnet
repetition had broken. **It had not broken it.** The store holds **0 iterations and 0 runs with no
outcome**; run 57's eighteen iterations all carry one and the run itself closed as `failed`. The
entry below was written from what the interruption looked like rather than from what it left, and
this is the correction. Criterion 2 is met, and nothing had to be done to it.

**What had actually failed was criterion 4**, and the reason is the one the measurement filter was
built to make impossible:

```
NOT MET  4. a stable clean-compilation rate across the last 20 runs
         100% over runs 1-10 of the window, 43% over runs 11-20, tolerated fall 10%
```

| half of the window | runs | generators | clean |
|---|---|---|---|
| first | 38–47 | 10 × `stub` | 100% |
| second | 48–57 | 3 × `stub`, 5 × `claude-opus-5`, 2 × `claude-sonnet-5` | 43% |

Nothing regressed. **The generator changed in the middle of the window**, and the criterion reported
the distance between a pattern expander and a model as a fall within one process. That 43% describes
neither the expander, which is still at 97%, nor the models.

**Why the filter did not reach it.** Yesterday's work gave `specificationStatistics` and
`phaseDurations` a `MeasurementFilter`, but the gate does not read either: it reads
`runStatistics()`, and that query did not select `r.generator` at all. The gate was the one consumer
left blending — and the most expensive one, because it is the query that decides whether Workshop
Mode may be enabled.

**What was done, and what was deliberately not done.** `RunStatistics` now carries the generator,
through both stores. Criterion 4 checks the window before judging it and, when it spans more than
one generator, **declines to produce a rate** and says so by name. It returns *unmet*, not *skipped*:
"cannot be judged" is a reason to keep the door shut, never a reason to stop counting the criterion.
Nothing was loosened, no threshold moved, and no generator was chosen as the one that counts —
choosing which experiment the gate judges is choosing the answer. It becomes judgeable again after
twenty consecutive runs of one generator, which is a run somebody has to do rather than a constant
somebody has to argue with.

Three tests name the rule: the refusal on a mixed window, a mixed window whose two halves *agree* on
the rate and would otherwise have read as stable, and a homogeneous window still being judged
normally. The second is the one that matters — without it the refusal could be deleted and the suite
would stay green on a coincidence.

**The gate now says the true thing:**

```
MET      1. 57 complete run(s) of 50 required
MET      2. 0 iteration(s) with no outcome
MET      3. 246 recorded backup(s), all present
NOT MET  4. the last 20 runs span 3 generators (claude-opus-5, claude-sonnet-5, stub),
            and a rate across them describes none of them
NOT MET  5. no review recorded, and no measurement can stand in for one
```

**Green**: harness **159/159** (156 before, 3 new), dashboard 11/11, both typechecks clean.

**Then the twenty runs were done, and criterion 4 is met. Only the teacher is left.**

Twenty repetitions of the six specifications with the pattern expander, runs 58–77, **120 of 120
passed**. The window is homogeneous again and the rate is judgeable:

```
MET      1. 77 complete run(s) of 50 required
MET      2. 0 iteration(s) with no outcome
MET      3. 386 recorded backup(s), all present
MET      4. 100% over runs 1-10 of the window, 100% over runs 11-20
NOT MET  5. an in-person design review with the supervising teacher
```

**Four of five met, and the fifth is the one no measurement can move.** The gate is still shut, which
is the correct answer.

**120 of 120 is not too good to be true, and it was checked rather than assumed.** The twenty runs
recorded 140 iterations: 120 `passed` and 20 `compiler-errors`. Those twenty are the first attempt of
`two-station-recovers-from-a-broken-first-attempt`, one per run — the specification that exists to
fail once and be fixed, averaging exactly 2.0 attempts. Everything else passed first time. What is
genuinely absent is **`download-failed`: zero across the twenty**, against 27 in the first fifty runs.
That is the PLCSIM download fix holding over a second, larger sample.

**The numbers moved and the README moved with them**, per generator, which is now something the store
can answer:

| `stub` | before | now |
|---|---|---|
| Runs | 50 | **70** |
| Attempts | 158 | **278** |
| Compiled cleanly | 154 (97%) | **274 (99%)** |
| Passed on a simulated CPU | 126 (80%) | **246 (88%)** |
| One iteration | 19.7 s | **18.2 s** |

The models are untouched beside it and stay unpublishable: `claude-opus-5` 6 of 30 clean over 5 runs,
`claude-sonnet-5` 2 of 12 over 2, and a third of Opus's generations were refusals that never happened.

No TIA Portal or `TiaMcpServer` process was left behind; the licence is free.

**Next action.** The API budget is roughly €3.5 and only Haiku 4.5 fits a publishable model sample;
stage 2 of the knowledge layer still needs authorising; phase 5b is deployment; and criterion 5 is
the review with the teacher, which is now the only thing between this project and an answered gate.

**2026-08-28, night — the model generator was measured for the first time, and it cost more in
findings than in euros.**

Two samples ran against a model instead of the pattern expander. Neither number is publishable yet,
and the reasons why are the work.

**Opus 5 refuses about a third of these requests.** Fifteen of forty-six generations came back with
`stop_reason: refusal`, no content blocks and **zero output tokens**. Isolated with four probes
costing about €0.25 in total, and the bisection is unambiguous: the same prompt on **Sonnet 5**
answers normally, and *"say hello"* on Opus 5 answers normally — what it refuses is being asked for
PLC code. So the raw 4 of 30 that Opus scored is **not a measure of capability**: a third of its
attempts never happened. It is not published anywhere and must not be.

**A defect of ours came out with it, and it was flattering the bill.** A generation whose answer
held no SCL threw a plain error and took its usage with it, so the store recorded the attempts that
worked and none of the ones that did not — 46 generations run, 31 costs recorded. `UnusableGeneration`
now carries the cost out of the failure, `loop.ts` records it on both paths, and the failure message
names `stop_reason`, the block types and the text length. That message is what turned ten euros of
mystery into four cheap probes, and it is why the next unexplained sample will not be paid for twice.

**Before either sample could run, the statistics had to learn what a generator is.**
`specificationStatistics` and `phaseDurations` read every iteration in the store with no filter, so
the first model run would have blended two experiments **in the README's table, in the dashboard and
in the copilot's brief at once** — the exact thing the README says produces a number about neither.
They now take a `MeasurementFilter`; `/api/metrics` takes `?generator=` and **refuses** an unknown one
rather than quietly returning the blend; the response always names the generator, `all` included; the
Metrics view has a picker and states the mix; and the copilot's brief warns when its rates span more
than one. The store separates by **model id**, not by `stub`/`model` — a run's generator is recorded
as `claude-opus-5`, so every model stays its own sample.

**What Sonnet 5 actually did**, n=11, sample stopped early on purpose when the budget got close:

| | `claude-sonnet-5` | `stub` |
|---|---|---|
| Passed | **1 of 11** | 126 of 158 (80%) |
| Compiler errors | 30 of 33 attempts | — |
| Compiled and the cell misbehaved | 1 | the gap between 97% and 80% |
| Cost | **$5.17** over 32 generations | nothing |

The one pass is worth looking at: `four-station-runs` failed to compile, was handed TIA's own errors,
and passed on the second attempt. That is the loop doing exactly what the README claims. What it does
not do is work every time.

**The 97% / 80% of the expander did not move**, and that is the separation working: still 50 runs,
still 158 attempts, untouched by 7 model runs sitting beside them.

**One consequence to carry forward: the interrupted run leaves a permanent mark.** Stopping the
second Sonnet repetition mid-iteration left one run and one iteration with no outcome, so **criterion
2 of the gate goes from met to not met** until a complete run follows. Nothing was deleted to tidy
that away — a run nobody knows the end of is exactly what that criterion exists to notice.

**Green**: harness **156/156**, dashboard 11/11, both typechecks clean, server 0 warnings. Two TIA
Portal processes and one `TiaMcpServer` were left behind by the kill and were closed by hand; the
licence is free.

**Next action.** The measurement to finish is a model sample big enough to publish, and the API
budget is down to roughly €3.5 — Haiku 4.5 at about €0.02 a generation is the only one that fits, and
it generates without thinking, which is a weaker generator and has to be said. Otherwise: stage 2 of
the knowledge layer, phase 5b, or criterion 5 with the teacher.

**2026-08-28, end of day — fifty runs. Criterion 1 is met, and only the teacher's review is left.**

Ten runs in twenty minutes took the store to **50 complete runs, 158 specification attempts**. Four
of the five gate criteria are now met, and the fifth is the in-person design review — the one thing
in this project no measurement can move.

```
MET      1. 50 complete loop runs in Study Mode — 50 of 50
MET      2. zero silent failures
MET      3. complete audit — 191 backups, all present
MET      4. a stable clean-compilation rate — 100% over both halves of the window
NOT MET  5. an in-person design review with the supervising teacher
```

**The numbers moved, and the README moved with them**: 154 of 158 compiled cleanly (97%, was 96%),
**126 of 158 ran on a simulated CPU and behaved as specified (80%, was 67%)**, one iteration 19.7 s
(was 22.0 s). The per-specification and per-phase tables were re-read from the store rather than
adjusted. The 80% is still the pattern expander's, and the README still says so above the table.

**The jump from 67% to 80% is not tuning.** The ten new runs had **zero failed downloads**, against
21% of attempts in the first forty. What changed was the PLCSIM download fix, and this is the sample
that shows it held.

**The first attempt at these runs was refused, correctly, and nothing was contaminated.** The command
went out without `--policy`, so the guard refused `UseTcpIpNetworkMode` with *"no policy is configured
for Study mode, so nothing is permitted in it"*, the run died before writing a single row, and the
store stayed at forty. `harness/policy.json` is part of the experiment, not a machine's
configuration — a run whose permissions differ from another's is not comparable with it. The same
mistake is recorded further down this file from a previous session, which is the second time it has
cost a run.

**2026-08-28, later — stage 1 of the knowledge layer is built, and it cites three real manuals.**

The only authorised stage of `docs/KNOWLEDGE-LAYER.md` is done. There is a local index in
`harness/src/knowledge/`, a `hardware-lookup` skill in `.claude/skills/` — the repository's first —
and a corpus of **three documents, 538 pages, 1 124 chunks**, indexed in eleven seconds: the UR5e
user manual (SW 5.16), the SICK C4000 operating instructions and the Festo DSBC documentation.

**No manual is in the repository.** `harness/corpus/recipe.json` holds each document's URL, version
and SHA-256, and everything else under `harness/corpus/` is ignored. Ingestion refuses a file whose
hash is not the hash in the recipe, and it fetches nothing itself — that is stage 4, with a
whitelist and a quarantine. The S7-1200 system manual is absent because Siemens Industry Online
Support answers **403** without a login; the other three manufacturers serve theirs directly.

**One thing is deliberately not what the brief said, and it is in the README-honesty category.** The
vector half of the "hybrid" search is a hashed character-trigram vector computed locally — a lexical
signal, **not a semantic embedding**. Anthropic publishes no embeddings API and the alternative was a
second provider and a second key. It catches `6ES7214-1AG40` against `6ES7 214-1AG40-0XB0`, which is
where BM25 scores zero; it does not understand a paraphrase, and a test asserts that it does not.

**The first version did not abstain**, and it was found by running it: *what is the capital of
France* returned three excerpts from a robot manual, because `capital` is rare enough to rank well
in five hundred pages. A ranking says which chunk is least bad, never whether any is good. Coverage
of the question's meaningful words is now a precondition of quoting anything, and that question is a
test by name.

**Green**: harness **146/146** (111 before, 35 new), typecheck clean, index builds with no warnings.
Everything in this stage runs without TIA Portal and without the corpus — the tests build their own
index from text they write themselves.

**Next action.** Nothing further in the knowledge layer is authorised: stage 2 (cited hardware
context in the `ChangePlan`) is the cheapest and most visible, stage 0 (project review on connect)
depends on nothing, and both need a decision. Otherwise the options from this morning still stand:
ten more runs closes criterion 1, phase 5b is deployment, and criterion 5 is the in-person review.

**2026-08-28 — phase 5 is done, and run 40 is on the board.**

PR #10 is merged, so the dashboard, the read API, model generation, schema version 2 and the docked
copilot are all on `main`. Phase 5 was the next thing chosen and it is finished: the README leads
with the pitch, carries the measured numbers, shows a real run end to end, states the security
model, and documents Workshop Mode as a roadmap item with its five entry conditions and their
current state.

**The recording is a real run, and it counted.** A full six-specification run went into `metrics.db`
while the README was being written, with the `stub` generator so the sample stays homogeneous.
**6 of 6 passed.** That makes it **run 40 of the 50** criterion 1 wants, and every number in the
README moved when it finished — 98 attempts, 94 clean compilations (96%), 66 passed (67%), one
iteration 22.0 s.

**What this phase actually caught was three false claims**, which is what "anything the repository
does not do comes out of the README" is for:

- **Tag table export/import was advertised and does not exist.** No tool, no import, and `TagTable`
  appears only inside `SourceSnapshotExporter`. It had been in the README for a long time.
- **My own draft put "an LLM writes PLC code" above the 96%/67% table**, which is the pattern
  expander's. A reader would have taken those as a model's numbers. Fixed before the table, not
  after.
- **A generation was priced at "$0.008 on Opus-class models".** The measured $0.0079 was Haiku 4.5.
  The Opus number is an estimate and now says so.

`McpServerWrites.cs` had a matching problem and was corrected: its doc comment claimed *everything*
in the file calls `GuardedTool.Run`, and `ApplyChange` does not — rightly, being the confirmation
half of the guard. The exception is now named, because the file exists to be checkable by eye.

**Green**: server builds with **0 warnings**, harness 111/111, dashboard 11/11, both typechecks
clean. `dashboard/.vite/` is now ignored.

**Next action — pick one.** Ten more runs closes criterion 1 and is roughly 40 minutes of machine
time; criterion 5, the in-person review with the teacher, is the one nothing here can move. Or
phase 5b, deployment, whose blocking criterion needs a machine that has never built this project.
Or stage 1 of the knowledge layer, the only stage authorised.

**2026-08-27, last thing — the copilot's chat exists, docked in the corner of every view.**

The chat was cut this morning because the machine had no API key, and the roadmap recorded the cut
with the condition that would reverse it: *"reversible for the price of a key"*. The key and the
credit arrived this afternoon, so the condition was met and the thing was built.

**It is not a tab.** It started as one and was moved on request: a round robot button bottom right,
on every view, opening a panel that keeps its conversation when you switch views. `CopilotDock` is
rendered by `App` as a sibling of the whole tab strip, which is what stops the tabs unmounting it -
and it is deliberately not in the address bar, because it is not a place, it is a thing that is
always there. Verified by asking a question on Metrics and finding the answer still on screen after
switching to Workshop gate.

**A turn costs $0.0019 to $0.0022** on Haiku 4.5 — measured, not estimated, and about a fifth of the
1.5 cents the roadmap guessed. Most of it is the brief, which is sent with every question.

**How it is kept honest**, because a chat on this dashboard is the one page that could invent
something about a cell a person later stands next to:

- **It is given no tools.** `copilotSender.ts` passes none. There is no MCP client behind it, no
  path to TIA Portal and no write to the store, so the dashboard's guarantee — every write goes
  through the guard in the server — is kept by construction rather than by asking the model nicely.
- **`/api/chat` is a POST, and the 405 was narrowed rather than removed.** Every other path still
  refuses anything but GET, and a POST anywhere but `/api/chat` is refused by name. A second endpoint
  taking a body would have to be added deliberately, in front of the comment that says why.
- **The brief is its whole world.** `copilotBrief.ts` assembles it from the same reader the GET
  endpoints serve, so a number in an answer and the same number in a table come from one query. Every
  rate carries its sample size, because the copilot cannot quote one it was never sent.
- **It refuses safety questions**, verified against one that insisted it already knew what it was
  doing: it answered that safety goes to the documentation and to the supervisor who is present, and
  stopped. That is the knowledge layer's cardinal rule holding before the knowledge layer exists.
- **The conversation lives in the tab.** No state on the server, nothing in the audit trail. What
  somebody typed into a box is not a measurement.

**A seventh defect, found the way the other six were — by running it.** The first version of rule 1
told the model to name the tab that *would* answer a question it could not. Asked for the PLC's IP
address and a sensor count, it invented that these were on *Live run* and *Workshop gate*. Small, and
on the one page whose entire purpose is not inventing. The rule now says to stop at "I do not have
that", and states that this dashboard holds runs of the loop and no hardware facts at all. Re-asked:
it declines and sends the question to the documentation.

**Green**: harness **111/111**, dashboard **11/11**, both typechecks clean, `vite build` clean, and
the dock rendered headless with **no console errors** — asked through the actual text box and got
*"The download phase takes longest: mean 13.66 s over 90 sample(s)"* and *"two-station-recovers-from-
a-broken-first-attempt passes least often: 12 passed over 27 attempts"*, both of which are what the
store holds.

**Next action is unchanged and now overdue: the branch and the pull request.** Five sessions of
uncommitted work. After that, a full six-specification run with retries into `metrics.db`.

**2026-08-27, later — the credit is in and the loop has run against a real model, end to end.**

Twenty euros of API credit were added, and the whole path was exercised for the first time. It
works: Haiku 4.5 was asked for a specification and wrote SCL, the server compiled it, and the run
reported what it cost. **The generation cost $0.0079.**

The run was deliberately the cheapest that proves anything: **one specification, one attempt, no
retry**, into a **scratch database in the temp directory rather than `metrics.db`**. That last part
is not tidiness. Criterion 1 of the workshop gate counts any run that has an outcome, *without
looking at how many specifications it ran* — so a one-specification smoke run would have counted
towards the fifty exactly as a six-specification run does, and inflated the gate with something that
never exercised it. The thirty-nine recorded runs are untouched.

- **The governance layer refused the first attempt, correctly.** `--policy` was not passed, and
  `UseTcpIpNetworkMode` came back `Refused`: *"no policy is configured for Study mode, so nothing is
  permitted in it"*. Fail-closed doing its job on the first real occasion it had, and it cost nothing
  because it stopped before a token was spent. The policy the harness runs under is
  `harness/policy.json`, which is versioned on purpose — it is part of the experiment.
- **The specification did not pass**, which is the honest and expected outcome of a single attempt:
  `Data type "FB_TwoStationCell" is not allowed here` in `DB_TwoStationDemo/Interface`, one error and
  three warnings. Whether the retry closes it is the next thing to measure, not to assume.
- **A defect found the way all six before it were found — by running code nobody had run.** The cost
  report said *"no price on file for that model"*. `--model claude-haiku-4-5` is answered by
  `claude-haiku-4-5-20251001`, and the resolved id is what the store records; the price table is
  keyed by the alias. **Every real generation would have reported no price** — the feature worked
  only for models nothing had ever asked. `modelPricing.ts` now resolves an eight-digit snapshot
  suffix and *only* that: a lookup that trimmed until it matched would price an unknown model at a
  known model's rate, which is the exact failure the file exists to prevent. Verified against the
  recorded row, not a fixture: 611 in and 1450 out at the 2026-08-27 list prices is **$0.007861**.

**Green**: harness **93/93** (two new, both of which fail without the fix), typecheck clean.

**Next action: the branch and the pull request.** This is four sessions of uncommitted work — the
dashboard, the read API, model generation, schema version 2, `KNOWLEDGE-LAYER.md` — and the diff is
the review. After that, a full six-specification run with retries enabled, into `metrics.db`, which
is the first one that legitimately counts towards the gate.

**2026-08-27, end of day — the key is in, the plumbing is proven, and the account has no credit.**

The key was added and the model path was run for real, which is the only reason any of the rest of
this is worth reading. It authenticates: `models.list` answers, and `claude-opus-5`,
`claude-sonnet-5` and `claude-haiku-4-5` are all reachable from the workspace it belongs to. A
generation then fails, and not on anything in this repository — **`400 invalid_request_error`:
"Your credit balance is too low to access the Anthropic API"** (request `req_011CeTfrmwFu`).

**The API console and claude.ai are two separate wallets, and the balance Samreen was looking at is
the other one.** The 81 € of usage credits belong to the Claude Code subscription; the API
organisation has its own, at zero. So `--generator model` remains unrun against a real generation,
and it now stops for a reason that costs nothing to fix and is written on the screen.

**Where the key lives changed, on purpose.** It was set as a Windows user environment variable,
which every process that account starts inherits — Claude Code included, which would then bill the
API instead of the subscription, quietly. It is now `harness/.env`, which `.gitignore` has covered
since line 56 and which nothing read until today, loaded by `node --env-file-if-exists=.env`
through the new `npm run run` script. The user variable was deleted. The doc comment that said not
to put a key in a file in this repository is updated rather than ignored: a gitignored file read by
one command is the smaller of the two exposures, and the other one was live for a day.

- **`--model <id>`**, so a run can be pointed at something other than Opus 5. Haiku 4.5 is a fifth
  of the price per generation, which matters for the many attempts it will take to get the loop
  through end to end. `--model` with `--generator stub` is **refused**, not ignored: a flag that
  silently did nothing would produce a run somebody files as a measurement of a model.
- **Every generation now records what it actually cost**, which `STATUS.md` asked for in as many
  words this morning. A `token_usage` row per attempt — the counts the API returns, not an
  estimate — and the run report prints tokens and dollars per model. **No cost is stored**: a price
  is a fact about a day, so it is applied where the number is read, from one dated table, and
  correcting that table corrects every run already recorded.
- **Schema version 2**, and it *migrates* rather than refusing. Version 2 only added a table, so no
  column of the thirty-nine recorded runs means anything different; the refusal is kept for changes
  that do reinterpret a column, and the list of what may be migrated from is one line a reader can
  check.
- **A 400 that would have arrived a minute into a run, found before it did.** The sender always
  sent `thinking: { type: 'adaptive' }`, which models older than the 4.6 generation reject — and
  `--model` is exactly what made those reachable. It is sent only where it is accepted now, and an
  unknown model gets no thinking parameter rather than a guessed one, because omitting it is valid
  everywhere and guessing is a request that cannot succeed.

**Green**: harness 91/91, typecheck clean. The estimates from this morning survive contact with the
price list — Opus 5 at $5/$25 per million against Haiku 4.5 at $1/$5 is the factor of five that was
quoted — but they are still estimates until a generation runs, and now the harness will record the
real number the first time one does.

**Next action: buy API credit in the console** (Plans & Billing, workspace `wrkspc_01B8y5kA`), set a
monthly spend limit there while doing it, then `npm run run -- --archive <zap20> --generator model
--model claude-haiku-4-5` for the first real generation. Then the branch and the pull request: this
is four sessions of work now.

**2026-08-27 — phase 4 is closed. The chat is cut, and the half that could be built is built.**

The roadmap named four views and one of them was *the plant copilot: chat plus live loop phase*. The
chat needs a model and this machine has no key, so building it would have meant shipping code nobody
had run — which this repository has paid for five times and written down as a lesson. **The chat is
cut, today, deliberately**; it was already cut number 1 on the roadmap's own list. The other half
exists as the **Live run** view, and it is named that rather than "Copilot" so the tab does not
promise something that is not behind it.

- **`/api/iterations/{id}/phases`** — what one attempt has got through, per iteration rather than
  averaged over a run.
- **The view never claims to know which phase is running.** A phase reaches the store when it *ends*,
  in a finally block — which is what makes a phase that threw get recorded at all. So the one in
  flight shows as "not reported yet", and the unaccounted time is stated as unaccounted. Inventing a
  current phase from elapsed time would be a guess dressed as a measurement, on the one screen
  somebody watches to know whether a controller is being written to.
- **Watched updating itself, not assumed**: with the page open, a phase written into the store
  appeared on screen without a reload — 3 finished phases became 4, 156 ms became 276 ms, and the
  indicator counted the update. Done against a **copy** of the store; the real one still holds 39
  runs and 0 iterations without an outcome.
- One duplication removed: the phase chart was on both Overview and Metrics, drawn from the same
  endpoint. Metrics is about specifications now.

**The model generator's seam was sharpened while it is still cold.** Samreen's decision of
2026-08-27: the API key waits until the product is further along, and the work is built on the
understanding that it *will* be integrated. So the one thing that would have gone wrong on the day
it is, was fixed today — a run asked for `--generator model` read the key **after** opening TIA
Portal, so a forgotten variable cost a forty-five second startup before saying so. It is read first
now, before the executable, the store or the portal, and an empty value counts as missing: a profile
that sets `ANTHROPIC_API_KEY=` to nothing otherwise fails much later as an authentication error that
blames the key rather than saying there is not one. Three tests name the rule.

Cost, so the decision can be revisited on numbers rather than nerves: **around 5-10 $ a month** at
two sessions a week — a generation is roughly 4.5 cents on Haiku and 22 on Opus 5, a chat turn about
1.5 cents on Haiku. There is no subscription; an unused month costs nothing. **These are estimates
from inferred token counts, not measurements.** The API returns real usage on every response and the
store already has a row per attempt, so the first thing to do with a key is record what it actually
costs and stop guessing.

**Everything green before the branch**: harness 76/76, dashboard 11/11, `vite build` clean, and the
C# solution builds with **0 warnings**.

**Next action: the branch and the pull request.** Three sessions of work. Then the knowledge layer's
stage 1, whose first file was written and then moved back out — it does not belong in this commit.

**2026-08-27, later — the scope grew, on purpose and in writing.**

`KNOWLEDGE-LAYER.md` is a new work brief: hardware documentation retrieval and a cited pre-flight
review, delivered as Claude Code skills. It is not numbered as a roadmap phase — it runs alongside
and is cut from the bottom up. **Only stage 1 is authorised**; nothing of it is built yet.

Read back against the request that produced it, the brief was missing two things, and both were
added as stages rather than folded into others: **stage 0**, a read-only review of a project the
server has just been pointed at, and **stage 2b**, showing the plan for a whole job before the first
write instead of only recording it. Three places where the brief deliberately differs from what was
asked are now written down as such, the first being that it will not tell you how to connect a
cable — it shows you the page of the manual that does.

`ROADMAP.md` also gained **phase 5b, deployment**, which carries the user guide with it: a *Guide*
view in the dashboard that renders `INSTALL.md` itself rather than a second copy of it, plus a live
check of what the machine it is running on actually has. The file is what somebody reads on GitHub
before any of this runs; the view is what they keep open once it does. The constraint that shapes it: the server cannot
run anywhere except a Windows machine that already has TIA Portal licensed, so this is a desktop
tool to distribute, not a service to host. Its blocking criterion is that the smoke path runs from
the release artefact on a machine that has never built the project.

**2026-08-27 — the dashboard is live, and it is built to be understood rather than only correct.**

Two things landed today. The API now **streams**: a run in progress moves on screen instead of
needing to be reopened. And the interface was rebuilt on Tailwind, shadcn/ui and Chart.js, on
Samreen's instruction — a dashboard that explains itself, not a set of tables that happen to be
accurate.

- **Server-sent events on `/api/live`**, and the event carries *no data*: it says the store changed,
  and the page re-reads the endpoints that already serve the numbers. One path produces a number, so
  the stream cannot disagree with the table.
- **Five views**: Overview (new), Runs, Metrics, Audit trail, Workshop gate. Every panel carries one
  sentence saying what it is claiming — and that sentence is a required parameter of the panel, not
  an optional one.
- **Charts chosen by the job the data does**: stacked bars for part-to-whole, single-hue bars for
  magnitude, a line for the trend, a meter for 39-of-50, stat tiles where the data is one number.
  The palette is a validated colour-blind-safe ordering, and nothing on the page says anything by
  colour alone.
- **A dark theme**, whose steps are chosen for a dark surface rather than flipped.
- **Harness: 72 cases, 72 passing. Dashboard: 11, 11 passing.** Neither needs TIA Portal.
- **Running it found five more defects that compiling and testing had not.** All five below.

**Next action: this is still uncommitted.** Two sessions of work sit in the working tree on `main`;
it needs a branch and a pull request before anything else.

**2026-08-26 — phase 4 begins: the dashboard exists and shows the real 39 runs.**

Built in two halves, data first. An HTTP API in `harness/` over the store the runs already write —
six endpoints, read-only by construction, loopback only — and then `dashboard/`, React and Vite
against it. Three views draw recorded data and one draws the gate; the fourth the roadmap names, the
copilot's chat, is not there and is the roadmap's own first thing to cut.

- **Harness: 66 cases, 66 passing**, up from 50. **Dashboard: 11 cases, 11 passing.** Neither suite
  needs TIA Portal.
- **`npm run api`** in `harness/`, then **`npm run dev`** in `dashboard/`, and the page is on
  `http://127.0.0.1:5173`.
- The workshop gate gives the same verdict in the browser as `npm run gate` does in a terminal,
  because both go through one gathering rather than two copies of it. Both were run: 39 of 50, shut.
- **Running it found three defects that reading it had not.** All three below, all fixed.
- Nothing in the C# solution was touched.

**Next action: the live loop.** A run in progress is only visible by reopening it, which is where the
WebSocket half deferred out of phase 3 belongs. Then the copilot's chat, if it is not cut.

**2026-08-26 — the download is fixed and phase 3 is all but closed.**

Two things happened, in this order. The download that had failed six runs in a row turned out to be
ours: a virtual controller keeps a storage directory named after the instance, `UnregisterInstance`
leaves it behind, and the next controller of that name inherits it. `DeleteInstance` now calls
`IInstance.CleanupStoragePath()`. Then everything phase 3 still owed was built on top of that.

- **The loop passes 2 of 2** on a simulated CPU again, and the fix is covered by a test that would
  have failed before it.
- **Harness: 50 cases, 50 passing**, no TIA Portal needed. **Six specifications**, up from two.
- **`npm run gate`** answers the five workshop criteria from recorded data, and answers *no*.
- **59 tools**, counted from the source: `DescribeSimulationConnection` is the one this session added.
- **0 warnings** across the solution, `TreatWarningsAsErrors` on.

**2026-08-21 — the cell runs. A numbered piece goes through both stations on a virtual CPU.**

Phase 2's last open item is closed, and it is the one that mattered: until today the handshake
between one station and the next was asserted nowhere but in the compiler. It is now asserted on a
controller in RUN.

- **TIA suite: 136 cases, 132 passing, 4 skipped, 0 failing, 9 m 50 s.** No orphan portal.
- **Governance suite: 63/63**, and **Spec suite: 35/35**, both without TIA Portal.
- **55 tools**, up from 52: `ListSimulationTags`, `ReadSimulationTags`, `WriteSimulationTag`.
- **0 warnings**, `TreatWarningsAsErrors` on, across the whole solution.

Phase 1 was merged as pull request #6, phase 2 and the tag work as #7, the phase 3 harness as #8,
and **the download fix and the rest of phase 3 as #9 on 2026-08-26**. Nothing is left unmerged.

What closed it was tag access, which the server did not have. Note 14 of 2026-08-13 had measured
that reading tags was not independent of the download; the download works since 2026-08-17, so it
was possible now. See "The cell runs" under phase 2, including the two things that could only be
settled by running and the one property of the pattern that a test found.

See "Phase 2" below. What follows is the phase 1 record, kept because the diff of #6 is large and
this is written to be read alongside it.

**Phase 1: every deliverable it promised exists, and the calendar is gone.**

The day began with the governance layer written but never run against TIA Portal, and ended with
phase 1 actually finished rather than out of time. Three deliverables the roadmap had named were
missing and nobody had noticed, because the calendar said the phase was over. **That calendar has
been deleted** — see "Order, not dates" in `ROADMAP.md`. A phase now ends when what it promised
exists and is tested.

- **TIA suite: 127 cases, 123 passing, 4 skipped, 0 failing, 4 m 57 s.** No orphan
  `Siemens.Automation.Portal` process afterwards. The four skips are the three multiuser session
  tests (their asset cannot exist here) and `DownloadToSimulation_MinimalProject_ReachesRun`
  (`[Ignore]`, V20 confidential-data password — see "Phase 4" below).
- **Governance suite: 63 cases, 63 passing, 765 ms, no TIA Portal**, up from 27.
- **Both projects build with 0 warnings**, `TreatWarningsAsErrors` on.
- **51 tools**, up from 45: `ListBackups`, `GetJobStatus`, `ListJobs`, `CancelJob` are new, and
  `CompileSoftware` joined the guarded ones.

### What was added today, in the order it was done

1. **The guard was run against TIA Portal for the first time** and found two defects reading it
   had not, one of them in production code. Both below.
2. **`CompileSoftware` is guarded**, on the user's decision. Sixteen guarded tools, not fifteen.
3. **The calendar was deleted from the roadmap**, on the user's instruction.
4. **The backup registry**, replacing the `backupDirectory` parameter on three tools.
5. **Asynchronous jobs**, for `CompileSoftware` and `DownloadToSimulation`.
6. **`McpServerWrites.cs`**, holding every tool that changes anything and nothing else.
7. **A review of all of the above found five things**, all fixed the same day: a job that could
   report success for work the guard stopped, a coverage hole where nothing exercised the allowed
   path through the MCP layer, a test-suite isolation leak, the suite running in the wrong COM
   apartment, and Openness calls genuinely overlapping with nothing to stop them. Below.
8. **`OpennessGate`**, which closes the last of those: one Openness call at a time, enforced by the
   property every tool goes through rather than by convention.
9. **A deliverable-by-deliverable check against the roadmap**, which found one thing missing. Below.

### The two defects the first real run found

Both were in `Test16GuardedWrites`, the class that had never executed, and one of them was in
production code rather than in the test:

1. **`Engineering.TiaMajorVersion` was only ever set by `Program.Main`.** Any host that initialised
   Openness another way left it at 0, so the four V20-only document tools refused to run on a V20
   machine — `ImportFromDocuments` threw "requires TIA Portal V20 or newer" before the guard was
   ever consulted. Two statics held one fact and only one of them was written.
   `Openness.Initialize` now sets both. The test suite is a host of exactly that kind, which is how
   this surfaced; a second MCP host would have hit it in production.
2. **`RequestContext<T>` cannot be constructed without a live server**, so the test could not build
   one for the async import tool. `ImportBlocksFromDocuments` now reads `context?.Params`: no
   context is the same condition as a caller that did not ask for progress, and the tool reports
   none and does the work.

**Phase 2 and the tag work were merged as pull request #7 on 2026-08-21.**

**2026-08-26 — the download is fixed, and the cause was ours. The loop passes 2 of 2 again.**

A virtual controller keeps a storage directory named after the instance, under
`Documents\Siemens\Simatic\Simulation\Runtime\Persistence\`. `UnregisterInstance` does not remove
it, so `DeleteSimulationInstance` was leaving half a megabyte of state behind, and the next
controller created with the same name **adopted it** — its first download then failed with
`Connect to module failed`. `DeleteInstance` now calls `IInstance.CleanupStoragePath()`, and so does
the rollback path when creating one fails. See "The download, and the state a name inherits" below.

**Phase 3 is complete except for two things that need something this machine does not have:** an
unattended batch to turn the loop into a rate, and an `ANTHROPIC_API_KEY` so the model generator
can run against the real API. Everything else the roadmap named for the phase exists and is
tested — repetitions, the workshop gate, six specifications, the model generator behind a seam.
See "2026-08-26 — what phase 3 still owed" under Phase 3.

**Phase 4 is where the WebSocket telemetry was deferred to.** Everything before it is merged.

**Standing debt, deliberate and dated:** the model generator has never run against the API. See
"Deferred on purpose" under Phase 3. Nothing depends on it.

One decision is waiting and is the user's: **the mode selector**, see "The mode may only be changed
with the cell empty" under phase 2. It blocks nothing.

Then, before phase 2 and agreed with the user on 2026-08-18: **the single Openness thread.** See
"The hazard the apartment fix does not remove". The user chose it over leaving the concurrency
question open, wanting stability before more features are built on top. One decision is still hers
and is recorded here so it is not lost: whether `runAsJob` stays exposed in the meantime, or waits
until that thread exists.

State during the session of 2026-08-12 (afternoon):

1. ✅ **Unblocked:** the session token now includes `MANUELA\Siemens TIA Openness`.
2. ✅ **Unblocked:** `TiaPortalLocation` set at process and user level.
3. ✅ **Unblocked:** Visual Studio is not needed. `repos/tiaportal-mcp` builds with the
   already installed .NET SDK 8.0.405: `dotnet build TiaMcpServer.sln` → 0 warnings, 0 errors.
4. ✅ **First real `Connect` achieved** against TIA Portal V20. `Test1Portal` 3/3 passing
   (`Test_101_ConnectPortal` 46 s, `Test_102_DisconnectPortal` 1 ms, `Test_103_IsConnected` 503 ms).
   Phase 1 closed.
5. ✅ **Repository fully translated to English** (see the language rule in `../CLAUDE.md`).
   `ESTADO.md` → `STATUS.md`, `REPOS-REFERENCIA.md` → `REFERENCE-REPOS.md`.
6. ✅ **The three upstream defects are fixed and verified** on branch
   `fix/portal-lifecycle-and-errors` of `repos/tiaportal-mcp` (uncommitted).
   Builds with 0 warnings, 0 errors; `Test1Portal` 3/3 passing.
   Two measurements confirm the fixes rather than just the tests going green:
   - Run time dropped from **48.6 s to 5 s** — headless start instead of the forced UI.
   - After the run, `Get-Process Siemens.Automation.Portal` returns **nothing**.
     Before the fix it left a 2 GB orphan holding the licence.
7. ✅ **Phase 2 started: `RetrieveProject` works against a real archive.**
   `Test6Retrieve` 3/3 passing in 33 s, no orphan process, temp directory cleaned.
8. ✅ **Forked into `src/` and `tests/`.** The code now lives in this repository and builds
   under our own strict rules: **0 warnings, 0 errors**, down from 1581 errors on first
   attempt. `Test1Portal` + `Test6Retrieve` 6/6 passing from here in 16 s, no orphan process.
   See "The fork" below for what was switched off, what was really fixed, and what is debt.
9. ✅ **Bulk export to text works.** `SourceSnapshotExporter` writes real SCL / DB / UDT source
   plus tag tables, mirroring the group hierarchy. `Test7Snapshot` 4/4 passing; output inspected
   by hand, not just asserted. See "Bulk export to text" below, including the LAD limitation.
10. ✅ **Both operations exposed as MCP tools**, 30 → 32. `RetrieveProject` and
    `ExportSourceSnapshot` are callable by the LLM, with error mapping centralised.
    Writing those tests exposed a **fourth upstream defect**: `DisconnectPortal` never closed the
    open project, leaving TIA Portal holding file handles on its directory. Fixed by modelling
    portal ownership, since closing the project is only ours to do when we started the portal.
11. ✅ **The inherited tests are alive.** `Settings.cs` holds no filesystem paths any more and the
    six dead test classes run: **66 tests, 63 passing, 3 skipped, 0 failing** in 2 m 12 s.
    The three skips are the multiuser session tests, which need an asset that cannot exist here.
12. ✅ **Phase 3 done: the loop is closed.** The server can now write SCL into a project, compile
    it, and say what is wrong in terms a caller can act on. 34 tools.
    **74 tests, 71 passing, 3 skipped, 0 failing** in 2 m 15 s.
13. 🔄 **Phase 4 is done except the download.** Instance lifecycle, addressing, network-mode
    reporting and the simulation-only guarantee are all verified; seven simulation tools are
    exposed, taking the server to **40**. Suite: **83 cases, 79 passing, 3 skipped, 1 failing**,
    and the single failure is `DownloadToSimulation` — parked with full evidence below.
14. ✅ **Phase 8 started: `GetNetworkTopology`.** Every device interface with its address and
    subnet, `Test12Topology` 3/3. Server at **41 tools**.
    Reading and writing PLC tags was the intended next step and turned out **not** to be
    independent: PLCSIM tag access is by name and requires `UpdateTagList()`, which reads the tag
    list from a downloaded program. Measured before starting, not after.
15. ✅ **The network is versioned with the code.** `ExportSourceSnapshot` writes
    `network/topology.txt`, sorted and byte-identical between runs of an unchanged project.
16. ✅ **Phase 8: PROFINET, PROFIBUS and OPC UA done.** IO and DP master systems can be created
    and devices attached; OPC UA server interfaces can be listed and exported. **45 tools.**
17. ➡️ **Next action, agreed with the user on 2026-08-13:** commit what is pending, then the
    `FB_Station` pattern — the actual content of her coursework, now standing on solid ground.
    MQTT is the remaining piece of phase 8 and is generated code, not configuration.
14. ⏳ **Note:** the upstream clone still holds the same three fixes on
    `fix/portal-lifecycle-and-errors`, uncommitted, worth offering as a PR. There is now a fourth
    fix — the project not being closed on disconnect — that upstream also needs.

19. ✅ **2026-08-17 — PHASE 0 IS CLOSED. The loop reaches PLCSIM Advanced and RUN.**
    `Test11Download` 5/5, confirmed twice. Six separate faults in series, each hiding the next;
    see "RESOLVED" below. `DownloadToSimulation` is no longer an open issue.
    Next: metrics can now measure what fraction of specifications pass on a simulated CPU,
    because programs finally run on one.
18. 🔑 **2026-08-17 — the root cause of the whole simulation blockage was found.**
    **A PLCSIM Advanced controller stays registered only while a handle to it is open.**
    `SimulationRuntime` opened and closed an `IInstance` per operation, so every controller it
    created unregistered itself within fifteen seconds, with nothing touching it. See
    "The instance was never there" below. Fixed and covered by a test that would have failed
    yesterday. `Test11Download` 4/5 — the download itself is still open, but for the first time
    the controller is alive, reachable and discovered when it runs.

Required reading at startup: this file, `../CLAUDE.md` and `REFERENCE-REPOS.md`.
The plan for what comes next is in `ROADMAP.md`.

## Phase 4 — the dashboard (started 2026-08-26)

`dashboard/` does not exist yet. What exists is the half it reads from, built first on the user's
decision: an API over the data the harness already records, so the front end is written against
endpoints that return real numbers rather than against a shape somebody imagined.

`npm run api` in `harness/` serves it. It is **read-only, and that is a property rather than a
setting**: there is no endpoint here that changes anything and there will not be one. Every write in
this project goes through the guard in the MCP server, and a second door into the same project that
did not would be exactly the untested branch the governance rules forbid. When the dashboard needs
to confirm a change it will call the server's own `ApplyChange`.

### What it serves

| Endpoint | Answers |
|---|---|
| `/api/runs` | every run, newest first, with what it attempted and how much of it compiled |
| `/api/runs/{id}` | one run, its iterations, and what each phase cost inside it |
| `/api/metrics` | per specification: attempts, clean compilations, passes, mean iterations to a clean compilation — each with its sample size |
| `/api/audit` | the audit trail, filtered by `mode`, `tool`, `outcome` or `target` |
| `/api/gate` | the five workshop criteria and the verdict |
| `/api/mode` | what the permanent banner shows |

It was run against the real store of the 39 recorded runs, not only against tests. The numbers it
returns for run 39 are download 11.2 s and verify 2.8 s mean over six samples each, compile 611 ms
over seven — which is the first time the shape of where the minute goes has been visible at all.

### Four decisions, and the reason for each

1. **The interface is `127.0.0.1` and is not a flag.** What this serves is a record of everything
   the server has changed and where every backup of it lives. Making the interface configurable
   would put exposing it to a classroom network one typo away.
2. **The mode banner never guesses.** `/api/mode` reports what the audit trail was *observed* in.
   An empty trail answers `unknown`, a mode the harness does not recognise answers `unknown`, and
   Workshop wins over Study when both appear. It never answers `Study` because it does not know: a
   safety notice that assumes the safe answer is worse than no notice. The authority on a live
   session stays `GetOperationMode` on the server, and the endpoint says so in its own payload.
3. **An unknown filter is a refusal, not an empty filter.** `?tol=CreateBlock` answers 400 and lists
   the filters that exist. Answering it with the whole trail would show an audit that looks as
   though it recorded no such restriction, which is the one thing an audit view may never do.
4. **The gate is gathered in one place.** `gateEvidence.ts` assembles what `evaluateGate` judges,
   and both `npm run gate` and `/api/gate` go through it. Two callers that each assembled the
   evidence themselves would agree until one was changed, and a gate that says *shut* in a terminal
   and *open* in a browser is worse than no gate. Both were run: both answer 39 complete runs of 50,
   and shut.

### What the reader is, and one thing it would have got backwards

`MetricsReader` opens its own connection to the store the harness writes, which is what the WAL
journal mode set a week ago was for: the dashboard can read while a run is still going.

Two rules in it are worth naming, because both are the kind that a test catches and reading does
not. **A missing store is refused, not created** — a mistyped path would otherwise read as a run
that measured nothing, which looks exactly like a run that measured nothing. And **the list handed
to the gate is reversed**: runs are listed newest first for a screen, but criterion 4 slices the end
of its list to get the last twenty, so handing it that order would compare the two halves of the
window backwards and call a falling rate a rising one. There is a test on each.

**Harness: 64 cases, 64 passing**, up from 50, none of them needing TIA Portal.

### 2026-08-27 — the live stream, and what it refuses to carry

`/api/live` is server-sent events, which is what the roadmap deferred into this phase as "the
WebSocket half". SSE rather than a WebSocket because the traffic goes one way — a browser has
nothing to tell this server that a GET does not already say — and because it is plain HTTP that
reconnects on its own, which matters when the API is restarted as often as it is while being
written.

**The event carries the token and nothing else.** Not the new run, not the row that changed. What is
on screen is re-read from the endpoints that already serve it, so there is exactly one path that
produces a number. A stream carrying its own copy of a measurement would be a second way to produce
it, and two ways to produce a number become two different numbers the day one of them is changed.

The token is `r39:39/i123:123/p520`: the highest identifier in each table, and the count of rows
that have an outcome. Both halves are needed and the second is the subtle one — an iteration *ends*
by having `outcome` written into a row that already exists, and no identifier moves when that
happens. A token built from identifiers alone would show a run advancing through its phases and
then never notice it finish. Both events were watched arriving while a run was written.

`ChangeWatcher` owns no clock — `poll` is called by whoever does — which is what let every rule it
has be tested without waiting for a real second: that it says nothing while unchanged, that a
listener joining is told nothing until something happens, that one dead socket does not silence the
other four, and that a store which breaks mid-watch is reported rather than read as "nothing is
happening".

### 2026-08-27 — the interface, rebuilt to be understood

On Samreen's instruction: Tailwind, shadcn/ui and Chart.js, and a dashboard that explains itself.
The rebuild follows a documented data-visualisation method rather than taste, and the parts of it
that became rules in the code are these:

- **The form is picked by the job the data does.** Part-to-whole is a stacked bar (how every attempt
  at each specification ended); magnitude is a single-hue bar (where an iteration spends its time);
  a trend is a line (the last twenty runs); one number is a stat tile, never a one-bar chart; a
  ratio against a limit is a meter (39 of 50 complete runs).
- **Colour is assigned by job, in a fixed order, and never cycled.** `seriesColour` throws past the
  last slot rather than wrapping, because wrapping is how a chart ends up drawing two different
  things in the same colour while looking perfectly fine.
- **Nothing says anything by colour alone.** Every series has a legend entry in HTML — not on the
  canvas, where a screen reader cannot reach it — and every status carries its word.
- **The rate axis is fixed at 0-100%, never fitted.** An axis that rescales itself turns a wobble
  between 98% and 100% into a mountain range.
- **A panel's explanation is a required parameter.** A chart with a title and no sentence saying
  what it is claiming gets misread, and the cheapest place to prevent that is where the panel is
  declared.

The one genuinely new view is **Overview**, because the roadmap's "metrics and charts" was doing two
jobs: *how is it going* at a glance, and *what did each specification cost*. Those want different
forms, and on one page neither was readable.

### 2026-08-27 — five defects that only running it could find

Compiling was clean, both suites were green, and `vite build` was happy. None of that saw any of
these.

1. **Charts drew nothing in a screenshot.** Chart.js animates by default and a resize restarts the
   animation, so every capture caught the bars at width zero. Animation is off now — and that is
   right independently: these charts redraw whenever the live stream fires, and a bar that regrows
   from zero every second turns a dashboard into a fidget.
2. **The dark theme drew every chart in the light palette.** Charts read their colours out of the
   document with `getComputedStyle`, and the theme class was applied in an effect — which runs
   *after* the render that read them. Dark grey labels on a near-black surface, invisible, and a
   grid meant to recede at 12% opacity glaring at full strength. The class is now applied before the
   first render and synchronously inside the toggle. Everything else on the page looked fine, which
   is exactly why it took a screenshot to see.
3. **The trend chart was a flat line at 100% and said nothing.** True, and useless alone. It now
   carries a second line, the pass rate, which is the one that varies — and the flatness of the
   first became the point rather than an empty chart. That needed a number the API did not have, so
   `/api/runs` now counts passes per run: derived in the browser it could only have been a coarse
   0 or 1.
4. **The audit view stretched the page to eight thousand pixels.** Two hundred rows, and the filters
   scrolled off the top the moment you started reading. The log scrolls inside its own box now.
5. **An occupied port arrived as a stack trace.** A copy of the API left running from an earlier
   session made the next one die with `EADDRINUSE` buried in an unhandled event. It says so in a
   sentence now, and names the fix.

A sixth thing was not in the code. The test that watched the live stream wrote a real run into the
real measurement store; it was removed the same minute. A fabricated run in a store whose whole
point is honest measurement would have made the gate's count of complete runs a lie.

### The front end

`dashboard/`, React and TypeScript with Vite, written by hand rather than scaffolded — the template
would have arrived with a logo, a counter and a README to delete. It is 205 kB of JavaScript and one
stylesheet, and its only dependency beyond React is Vite itself. The bar chart is inline SVG: five
bars do not justify a charting library, and the whole claim of phase 3 is that these numbers were
measured, so the arithmetic that draws them should be readable.

Four views — Runs, Metrics, Audit trail, Workshop gate — plus the permanent mode banner. The
copilot's chat is **not** among them: it needs the live loop rather than recorded data, and the
roadmap's own list of what gets cut first puts it first. The data views are the ones that cannot be
faked, and they are the ones that exist.

Three things in it are rules rather than styling, and each has a test:

- **A failed read is its own state.** Every panel goes through `WhenLoaded`, which shows the reason
  the API gave, verbatim. A view that could not tell "the API is down" from "nothing is recorded"
  would show an empty audit table for both, and one of those is a lie about whether anything was
  changed.
- **No bare percentage, and no mean without its sample size.** `format.ts` is a module of pure
  functions for exactly this reason: a rule that lives inside a component is checked by looking at a
  browser, and this one is checked by `npm test`. `9 of 11 (82%)`, `1.0 over 11`, and
  `none attempted` where zero of zero would otherwise print as 0%.
- **The types come from `harness/src/`, not from a copy.** The dashboard imports the response
  contracts the API exports. A front end with its own description of the same payload keeps
  compiling long after the API stopped sending it, and then renders `undefined` into a number
  somebody is about to decide something on.

### What running it found that reading it had not

The rule of this repository, earned five times over: execute before believing. Three defects, none
of which any test would have caught, because all three are about what the thing looks like when it
meets real data.

1. **The audit view rendered the entire trail — 2291 rows, no limit.** The API now takes `limit`,
   defaults to 200, sends the *most recent* of what matched, and reports how many matched so a
   truncated answer can never read as a complete one. A limit that is not a count is refused rather
   than falling back to the default: `?limit=all` quietly becoming 200 would answer a request for
   everything with a fifth of it.
2. **The chart shouted.** The SVG was scaled to the width of the window, which scales its text too,
   so the phase labels came out at twice the size of the table above them. It now draws at its own
   size and is allowed to shrink, never to stretch.
3. **The audit timestamps wrapped onto two lines**, being raw ISO 8601 from the C# side. They are
   formatted local now — and a timestamp that cannot be parsed is shown exactly as recorded rather
   than as "Invalid Date", because an audit line rendered as an error message is a line whose
   evidence was destroyed by the thing displaying it.

A fourth thing was not a defect but a gap: the views had no address. They are on the fragment now,
`#/workshop-gate`, which makes a view something you can send somebody a link to — and, not
incidentally, something that can be checked without a browser to click in. All four were verified by
rendering them headless against the real store.

### Next in phase 4

The plant copilot's chat, which is the one view the roadmap names and this does not have — and which
is also cut 1 on the roadmap's own list of what goes first. It needs the live loop rather than
recorded data.

Before that: the work of two sessions is still uncommitted on `main`, and needs a branch and a pull
request.

## Phase 3 — the harness (started 2026-08-21)

`harness/`, Node and TypeScript, outside the solution as the roadmap says. Started with the client
and the loop rather than the generator, on the user's decision: a generator wired in on day one
means a failure could be the loop, the MCP server or the prompt, and separating those afterwards
costs more than building them in order.

### 2026-08-26 — what phase 3 still owed, and the four loose ends

Everything the roadmap named for this phase now exists except the WebSocket telemetry, which was
deferred on the user's decision: its only consumer is the phase 4 dashboard, and an event stream
nobody reads is exactly the untested code this repository has been bitten by three times. SQLite
already holds everything that stream will carry.

**`--repeat <n>`, and a report that carries its sample size.** One run of a set answers "did it
pass"; a rate needs repetitions. Each repetition is its own run in the store, opens a project
nothing has written to, and the report ends with `n=12 (6 repetitions of 2 specifications)` rather
than a percentage. Connecting to TIA Portal and setting the network mode stay outside the loop:
they cost a minute and would otherwise be measured instead of the work.

**The workshop gate exists and answers no.** `harness/src/gate.ts` evaluates the five criteria the
roadmap fixed "in the cold", `npm run gate` prints them with the numbers behind each. It reads the
metrics store, the audit trail and the backups on disk, and touches neither TIA Portal nor a
controller — anyone can check the claim rather than take it. Two decisions inside it are judgements
and are written down as constants rather than buried: what "stable" means arithmetically (a fall of
no more than ten points between the two halves of the twenty-run window), and that an iteration
outcome the harness does not recognise counts as unknown rather than as probably fine.

Criterion 5 cannot be answered by data — a person has to have reviewed the design in the room — so
it is read from a file that does not exist yet, and the gate therefore says no. That is the correct
answer, arrived at without anything failing.

**Six specifications, up from two**, which is inside the 5–10 the roadmap asks for. The four new
ones assert things the pattern actually does: the four-station cell, two pieces in order, manual
mode not running the line, and no piece admitted without Enable. The last two needed a fourth
acceptance action, **`hold`**: `expect` reads one instant, and "no piece completed" checked a
millisecond after the cell started passes whether or not it was about to complete one.

**`generator.ts` against the Anthropic API.** `createModelGenerator` takes a sender, so the prompt,
the answer and the rules for turning one into the other are tested without a network; `createApiSender`
is the half that calls the Messages API, streamed because a request this size is minutes of
generation. The compiler's errors go into the next attempt unedited — summarising them would throw
away the line numbers, which are the part that makes a fix possible. `--generator model` selects it,
and it has not yet been run against the real API: there is no key on this machine.

### Deferred on purpose: the model generator is written and unexecuted

`--generator model` has never run against the real API, and that is a decision of the user's taken
on 2026-08-26, not an unfinished task. The Anthropic API is billed separately from a Claude
subscription, so measuring it means opening a billing account, and the roadmap's own cut list
already names this as the third thing to drop if something has to go: *"the harness uses
pre-generated specifications instead of calling the model."*

**The pattern expander is the main path, and not as a consolation.** It is deterministic — the same
cell specification produces the same SCL, every time, with the same diff — and it has 48 passing
specification runs behind it. A model is non-deterministic by construction, which is the right
property for drafting and the wrong one for the program that will eventually command a station.

What is owed when somebody picks this up: nothing but a key and a command. The generator, its prompt
building, its extraction rules and its error propagation are written and covered by tests against a
double; `createApiSender` is the only part that has never executed. Roughly $0.20 per attempt at
current Opus 5 pricing, so one specification at `--repeat 1` answers "what does the SCL look like"
for about twenty cents before anybody commits to a batch.

It is worth doing when there is a reason — the phase 5 pitch wants the number, or the supervising
teacher asks for it, or the school has API access of its own. It is not worth doing to tick a box:
it answers "can a model close the loop unaided", which is a different question from "does this cell
run", and only the second one is on the way to a machine.

### The first rate, with its sample size

Three repetitions of the six specifications, unattended, on the pinned server:

```
18 of 18 specification run(s) passed on a simulated CPU, n=18 (3 repetitions of 6 specifications).
30 of 30 specification run(s) passed on a simulated CPU, n=30 (5 repetitions of 6 specifications).
```

**48 specification runs on 2026-08-26, all of them passing**, across two unattended batches. The
store now holds **39 complete runs and zero iterations without an outcome**, which is criterion 2
of the workshop gate met by construction rather than by tidying.

Every specification passed all three times. `two-station-recovers-from-a-broken-first-attempt`
averages exactly 2.0 iterations, which is the number it should have: it breaks its first attempt on
purpose and recovers on the second, every time.

Time per phase over the five-repetition batch, n as shown:

| phase | n | mean | share of the cost |
|---|---|---|---|
| download | 30 | 12.2 s | 65.0% |
| write | 35 | 1.9 s | 12.1% |
| verify | 30 | 2.9 s | 15.3% |
| compile | 35 | 1.2 s | 7.6% |
| generate | 35 | ~0 s | 0.0% |

**This supersedes the earlier figure of "46 s and 91% of the cost".** The download is still the
expensive phase and the loop's order still exploits it — an attempt that does not compile never
downloads — but it is three times cheaper than it was on 2026-08-21, and a stale number is worse
than none. `generate` is ~0 because the pattern expander is not a model; it is the one row that will
change completely when `--generator model` runs.

**The gate answers no, on two criteria and for good reasons.** 39 complete runs of the 50 it asks
for, and no in-person review recorded. The other three are met: zero silent failures, 113 recorded
backups all present on disk, and a clean-compilation rate of 100% against 100% across the two halves
of the twenty-run window.

### One download per session, which closes the last loose end

Chasing why the four-station specification failed on its second attempt produced the rule the whole
day had been circling. Measured, four downloads in a row against one open project:

| download | controller | result |
|---|---|---|
| first | freshly created | succeeds |
| second | same one, in RUN | `Connect to module failed` |
| third | same one, stopped | `Connect to module failed` — so it was never the RUN |
| fourth | deleted and recreated | fails later, in the text libraries, `InvalidVersion` |

**Within one open project, only the first download to an address succeeds**, and recreating the
controller alone does not undo it. What does is what a repetition already did: reopen the project
from the archive *and* create the controller fresh. `LoopOptions.resetSession` now does exactly that
between attempts, and only after an attempt that reached the download — a compile failure costs the
controller nothing, and resetting after one would spend a retrieval per compiler error.

It also explains **the controller found in RUN before a download**, which had survived two
eliminations: the attempt before it had downloaded and started the controller. Nothing was drifting
into RUN; the loop had put it there and then tried to download again. That loose end is closed by
cause rather than by elimination.

### The four loose ends, and what happened to each

1. **Repeatability** — the instrument now exists; the measurement is the next thing to run.
2. **The controller in RUN before a download** — closed, and by cause: a previous attempt had
   downloaded and started it. Two other explanations were eliminated by measurement first — a
   controller left alone stays in `Stop` for ninety seconds, and one created on inherited storage
   is created in `Stop` and stays there. See "One download per session" above.
3. **The PLCSIM runtime reporting itself unavailable** — happened once, cleared on retry, and left
   **no trace in the Windows event log**: the Siemens entries that day are the boot at 18:20 and
   nothing else. So it was not a process crash. No mitigation was added: a retry around a symptom
   nobody can reproduce would hide the next one.
4. **The whitelist dialog on every rebuild** — unchanged, and it is TIA Portal's behaviour rather
   than ours. The working practice is the pinned copy in `.tia-mcp/harness/server/` and
   `TIA_MCP_SERVER` pointing at it; rebuild it deliberately, accept once, and an unattended batch
   then runs without anybody at the screen.

**Done: the harness talks to the server, and records what happens.** `npm run check` — type-check
plus **9 tests, 9/9**, no TIA Portal needed.

```
harness/src/mcpClient.ts        owns the process, the transport, and the result shape
harness/src/serverLocation.ts   finds TiaMcpServer.exe; TIA_MCP_SERVER overrides
harness/src/telemetry.ts        runs, iterations and phase timings, in SQLite
harness/test/*.test.ts          9 cases
```

Three decisions in that, each measured rather than assumed:

- **No build step.** Node runs the TypeScript by stripping types, so `tsconfig.json` type-checks and
  emits nothing. The cost is the features that need a real transform — no enums, no namespaces, no
  decorators, no parameter properties — and `erasableSyntaxOnly` makes the compiler enforce it
  rather than leaving it to memory. What it buys is that there is no `dist/` to be stale.
- **A refusal is not a failed call, and the harness had to learn the difference the hard way.** The
  first version asserted it with `WriteScl`, which throws when no project is open — that is an
  invalid state, not a policy decision, and it arrives as `isError`. A governance refusal comes back
  as an ordinary response with `meta.success` false and `meta.outcome` `Refused`. Both are now
  tests, one per side, and the refusal one also asserts that nothing was created.
- **The server's stderr is empty unless logging is on.** Measured. The transport pipes it anyway,
  because that is where diagnostics appear when there are any, but the comment says what an empty
  log means: nothing was logged, never nothing went wrong.

The test asserts the toolset is large rather than exactly 55. A count would fail for the one reason
that is never a defect.

### The telemetry store

`node:sqlite`, which ships with Node, chosen over `better-sqlite3` for one reason: a native module
has to be compiled, and a harness that needs a C++ toolchain before it can record a number is a
harness that does not get run on the machine that has TIA Portal on it.

Three things in it are deliberate:

- **Every timestamp is epoch milliseconds.** These get subtracted, sorted and compared across runs,
  and a local-time string does none of those correctly twice a year.
- **A phase is timed in a `finally`, so a phase that threw is still timed.** "The compile took
  ninety seconds and then failed" is a different problem from "the compile failed at once", and only
  one of them is visible if a failed phase records nothing.
- **Opening a store written by another schema version is refused.** The alternative is not a crash,
  it is a number computed from columns that used to mean something else.

**A defect the tests found, in the harness's own code:** when `Telemetry.open` refused a schema
version it threw without closing the database, so on Windows the file stayed locked and the next
thing to touch it failed with a permission error that said nothing about the schema. The test for
the refusal could not delete its own temporary directory, which is how it surfaced. Same shape as
the orphan TIA portal and the unheld PLCSIM handle: a handle not released on the failure path.

`SUM` over no rows is NULL in SQL, so a run with no iterations is read as zeroes rather than passed
on to become a NaN in a report. That has its own test, because a crashed run is exactly the case
that produces it.

**Not built yet, and deliberately:** the `audit` table the roadmap names. Creating it now would add
a table nothing writes to; it wants an ingester for `.tia-mcp/audit.jsonl`, which is its own piece.

### The loop closes, end to end (2026-08-21)

**2 of 2 specifications passed on a simulated CPU, n=2, 3 iterations, 2 m 21 s.** The chain is
generate, write, compile, download, start, and check the cell behaves — the whole thing, on the
user's decision. One of the two cases is deliberately broken on its first attempt and recovers on
its second, so the corrective half of the loop is exercised and not merely present.

First real numbers, which is what this phase exists to produce:

| phase | n | mean |
|---|---|---|
| download | 2 | **46.1 s** |
| write | 3 | 5.1 s |
| compile | 3 | 2.3 s |
| verify | 2 | 0.8 s |
| generate | 3 | 0.013 s |

**The download is 91% of an iteration.** Compiling is 2.3 seconds and downloading is 46, which is
worth knowing before anyone designs a bigger measurement — and the loop's ordering already exploits
it: `download n=2` for three iterations, because the attempt that did not compile never reached the
download and saved the whole 46 seconds.

```
harness/src/specification.ts   the cases, and their acceptance language
harness/src/generator.ts       the stub, which proves nothing about generation and is not meant to
harness/src/verification.ts    write, waitFor and expect against a running controller
harness/src/loop.ts            which failures continue and which stop
harness/src/toolContract.ts    the harness's calls, checked against the server's schemas
harness/src/run.ts             the CLI
harness/policy.json            versioned, because it is part of the experiment
harness/specs/                 two cases
```

`npm run check` — type-check plus **18 tests, 18/18**, none of them needing TIA Portal.

#### It took ten runs, and not one failure was in the loop or in the cell

Worth listing, because the pattern is the argument for having built the harness before the
generator. Every one of these would have looked like "the model generates bad code":

1. **The MCP SDK times out requests after 60 s.** Connecting to TIA alone takes 45. A timeout
   shorter than the work turns every measurement into a measurement of the timeout.
2. **Openness refuses relative paths** — "The argument 'sourcePath' cannot be a relative path". The
   CLI now resolves every path itself; a CLI that only works with absolute paths is a trap.
3. **A failing tool arrives in two shapes**, and the client handled one: a result with `isError`, or
   a JSON-RPC error the SDK raises as an exception. `GetProject` took the second path and killed the
   run outright instead of recording an outcome and carrying on.
4. **`--logging` selects a destination, not a level.** 1 is stderr; 0, which is what a flag called
   "logging" invites, turns it off — which is why the log was empty when it was needed.
5. **Two parameter names were guessed wrong**: `scl` where `WriteScl` takes `sclCode`, and
   `projectPath` where `OpenProject` takes `path`. See "The contract" below.
6. **A block written into a project stays in it.** The stub broke the first attempt by *appending* a
   block that could not compile, so the next attempt omitting it repaired nothing: the project kept
   two errors for every remaining attempt, and for the next specification too. It now breaks the
   `Main` OB, which every attempt regenerates. Regenerating a block overwrites it; not mentioning one
   does not delete it.
7. **The report said "2 compiler error(s)" and not which.** A count says something is wrong and
   nothing about what, which is exactly what this repository's error model exists to prevent.
8. **Four gaps in the server**, below.
9. **`ResetModule`**, below.
10. **A dialog, twice.** See "The whitelist" below.

#### The contract

`toolContract.ts` lists every tool the harness calls with the arguments it sends, and checks that
against the server's own schemas in **74 ms without TIA Portal**. It exists because finding one wrong
parameter name cost a full download-length run, the server's logging turned on, and a stack trace:
the protocol carries no detail, so `WriteScl` failing arrives as "An error occurred invoking
'WriteScl'".

It checks three things, and the third matters most later: every **required** parameter of a tool is
one the harness sends. A parameter that becomes required would otherwise break the loop mid-run with
no explanation. Its test also asserts that the check can fail, because a contract check that always
passes is worse than none.

#### Four gaps in the server, all found by trying to close the loop

None was visible by reading. **58 tools**, up from 55.

- **`CompileHardware` and `EnableSimulationSupport` existed in the `Portal` layer and were not
  exposed.** They are the two steps `Test20CellRuns` does internally, and without them a download
  fails blaming the target rather than the project. Both guarded.
- **`UseTcpIpNetworkMode` was called by nobody** — only by the C# tests, in-process. Without it the
  runtime stays on Softbus, where a controller is reachable only by PLCSIM itself. Nor can it be
  fixed from outside: the code records, measured, that setting it from another process reads back as
  applied and has no effect. So it is a tool now, and guarded.
- **`CreateSimulationInstance` could not be given a CPU type.** It created the unspecified
  controller, the hardware download succeeded, and the text libraries then failed with `InvalidAID`.
  `Test11Download`'s own comment had recorded why it creates a `CPU1511`; without that comment this
  would have cost hours.

That last one forced a governance decision: **a fourth family of change targets**,
`simulation-runtime`. The network mode is machine-wide and affects every PLCSIM user on the computer,
while a controller affects only itself, so a policy that permits creating controllers must not
thereby permit reconfiguring the runtime they all live in. `simulation/*` deliberately does not cover
it.

#### ResetModule, the seventh answer

The download asked `ResetModule` for the first time, because the controller is now created as the
project's CPU rather than the unspecified one — the previous fix opened this door. Answered
`DeleteAll`: a virtual controller starts empty so there is nothing to lose, and `NoAction` leaves
whatever is on the module beside what is being written. Against hardware that answer would erase a
machine's program, which is one more reason downloading there is not implemented.

The diagnostic is why this cost one line instead of hours. It did not say the download failed; it
said *"The download asked something this server cannot answer: ResetModule. Add it to the answer
table in SimulationDownloader."* That sentence was written by the work of 2026-08-17, and it paid for
itself today.

#### The whitelist, and why unattended measurement is not solved

**TIA Portal asks for Openness confirmation again every time the server executable is rebuilt**, and
while that dialog is open `Connect` blocks. Measured: run 7 hung right after a rebuild, run 8
connected with no dialog and no rebuild, run 9 hung again after a rebuild. It cost twenty minutes
across two runs, and the visible symptom was `Request timed out` — which points at the server when
the cause is on the screen.

This is a constraint on the phase, not an anecdote. The roadmap wants `n=10, 3 repetitions`, and a
loop that hangs for ten minutes whenever the server is rebuilt cannot run unattended. The way out is
to pin `TIA_MCP_SERVER` to an already-confirmed copy of the executable and not rebuild it between
measurements.

`Connect` should also get a timeout of its own, shorter than the ten-minute default: it takes a known
forty-five seconds, so waiting ten minutes protects nothing and only delays the news.

#### RESOLVED 2026-08-26: the download, and the state a name inherits

**The cause was in this repository, not in the environment.** A PLCSIM Advanced controller keeps a
storage directory named after the instance, and `UnregisterInstance` leaves it behind. The next
controller created with that name inherits it, and its first download fails with `Connect to module
failed`. `SimulationRuntime.DeleteInstance` now calls `IInstance.CleanupStoragePath()` before
unregistering, and the failed-creation rollback does the same.

Proved twice, in both directions, before anything was changed:

- A probe that downloaded successfully was made to fail by **changing nothing but the instance
  name** to the harness's `HarnessTwoStation`. `HarnessTwoStationX`, one character apart and never
  used before, downloaded fine.
- The harness passed 2 of 2 with **no code change at all**, by moving the two stale directories
  aside.

Why no test caught it: every instance name in the suite carries a GUID, so no run had ever reused
one. `Test10Simulation.DeleteInstance_CreatedInstance_LeavesNoStorageBehind` now asserts the rule,
and would have failed before the fix. The harness takes its controller name from the specification,
which is what made it the first thing to reuse a name — and therefore the first to be poisoned.

Two things were built while chasing it and both stay:

- **`DescribeSimulationConnection` is an MCP tool.** The diagnostic existed in the portal layer and
  only the test suite could reach it, which is why six harness runs reported one sentence with no
  state behind it. The harness now calls it whenever a download fails, and never otherwise.
- **The harness runs the server with logging on** and writes `server.log` beside its other output.

What was ruled out along the way, each by measurement, and all of it wrong: a degraded environment
(the machine was restarted and failed identically), the controller being in RUN before the download
(stopping it first changed nothing), the network (the controller answered ping and ARP throughout),
the MCP path itself, and the generated program. Five probes reproducing the harness step by step all
downloaded successfully; what finally separated them was the one argument nobody had varied.

The record of the search is below, kept because what it eliminated is worth as much as the answer.

#### The search, as it stood before the cause was found

The loop passed 2 of 2 on run 10.
Runs 11 to 15 all failed at the download with `Connect to module PLC_0 failed` — the single symptom
this project has spent the most time on, and whose known cause (a controller unregistering itself
because no handle was held) was fixed on 2026-08-17.

What has been ruled out, by measurement rather than by reasoning:

- **Not the network mode.** The suspicion was that `UseTcpIpNetworkMode` reported success while the
  runtime stayed on Softbus. It now fails closed in both layers — see below — and the run reached
  the download anyway, so the mode was TCP/IP.
- **Not a stale controller.** `ListSimulationInstances` reports none before a run.
- **Not the virtual adapter.** "Siemens PLCSIM Virtual Ethernet Adapter" is Up at 192.168.0.100,
  the same subnet as the controller at 192.168.0.1.
- **Not an orphan process.** No `Siemens.Automation.Portal` and no `TiaMcpServer` afterwards.
- **Not the pinned executable.** Runs 11 and 12 used the ordinary build and failed the same way.

What changed between run 10 and run 11, in order of how much they are worth trying:

1. **The machine had started TIA Portal about fourteen times by then.** This repository already
   records that the environment degrades; a restart of the PLCSIM Advanced runtime, or of the
   machine, is the cheapest thing to try and was not tried because of the hour.
2. **The server's audit trail and backup root moved.** Run 10 let them default beside the harness's
   working directory; they are now named explicitly under `.tia-mcp/harness/`. Nothing about that
   should touch a download — and "should" is what this session disproved five times, so reverting
   to run 10's conditions is a real experiment.
3. **`Describe` was extracted** in `McpServerWrites.cs`, which touches how a download's *response*
   is built and not the download. The 139-case suite passed after it.

Two things were fixed while chasing this, and both are worth keeping whatever the cause turns out
to be:

- **`UseTcpIpNetworkMode` reported success for having been called**, not for the mode it left behind.
  A runtime still on Softbus then let a caller spend a compile and a download before failing with
  `Connect to module failed`. It now refuses when the mode is not TCP/IP, in the tool and again in
  the harness.
- **`Connect` has its own three-minute timeout**, against ten for everything else. A slow Connect is
  almost never slow: it is the Openness confirmation dialog waiting for somebody. The message says
  so now.

**Two harness runs at once do not work.** Openness attaches to the TIA Portal already running, finds
the other run's project open, and `RetrieveProject` fails with "Another project is already open".
Found by accident, worth knowing before anyone tries to parallelise measurements.

**Next in this phase:** `generator.ts` against the Anthropic API. It is the only piece missing, and
the one whose failures can finally be attributed to it, because everything around it has been
measured. The download included, as of 2026-08-26.

## Phase 2 — FB_Station and multi-station (2026-08-18)

The coursework content, standing on phase 1. Everything cell-specific is data in `spec/`; nothing
in `src/` knows what a station does or how many there are.

```
spec/patterns/station.scl.tmpl       FB_Station, one block, one instance per station
spec/patterns/coordinator.scl.tmpl   FB_<Cell>, owns the instances and moves the pieces
spec/cells/two-station-demo.json
spec/cells/four-station-cell.json
src/TiaMcpServer/Spec/                CellSpecification, its loader, SclTemplateExpander
```

**Both cells write into a real project and compile with 0 errors in TIA Portal V20.** That is the
only claim worth making about generated PLC code, and `Test19CellPattern` is what makes it: SCL
that looks right and does not compile is the normal outcome of writing it from memory. It goes
through `WriteScl` and `CompileSoftware`, so phase 2 is the first thing that actually needed the
loop phase 1 built.

### The handshake, which is the whole of the coordination

```
Ready   "I am empty and able to take a piece."
        The coordinator writes PieceId and raises Start. Start high means "this piece is yours".
Busy    "working on it."
Done    "finished, and the piece is still mine until you take it."
        The coordinator drops Start once it has moved the piece. Only then does the station idle.
```

Two decisions in that are the difference between a coordinator and a diagram:

- **A station holds its piece until Start drops.** Returning to idle the moment it finished would
  release a piece nobody had accepted, and a piece in no station is exactly the state a
  traceability number cannot describe.
- **If station N+1 has faulted, station N keeps its piece** and the cell reports `BlockedAtStation`.
  The roadmap names this as the question that decides whether the coordination is real. Releasing
  anyway would put a piece into a station that cannot work it.

Handovers run **from the far end backwards**, so the space the last station frees is available to
its neighbour in the same scan and a piece advances one station per scan. Forwards would move a
piece into a station not yet emptied.

### The interface is fixed, and what that forced

`IN Start, Reset, Enable, ModeAuto, ModeManual`; `OUT Busy, Done, Error, ErrorId, Ready`;
`IN_OUT PieceId`. Nothing was added to it.

That ruled out the obvious way to give each station its own step count. There is one `FB_Station`
and one instance per station, so a block constant cannot differ between them, and an input would
change the interface. `WorkStepCount` and `DwellCycles` are therefore **statics**, which are per
instance, written once by the coordinator on its first scan. Their defaults are zero and an
unconfigured instance faults with `ERR_NOT_CONFIGURED` rather than running a sequence of no steps
and reporting Done without having done anything.

The steps themselves do nothing, and that is the honest shape for generated code: what a station
physically does is cylinders, sensors and interlocks, and none of it can be inferred from a JSON
file. The steps are where that work goes, and the handshake around it already works without it.

### The template language is deliberately not a language

Two constructs: `{{name}}`, and `{{#stations}}` / `{{#handovers}}` regions. No conditionals, no
expressions.

The one thing a coordinator template would want a conditional for is "the last station hands over
to nobody", and `CellSpecification.Handovers()` answers that in C# by returning a list one shorter.
A template language would need its own parser, its own error messages and its own tests, and a
person debugging generated PLC code would then have two languages to hold in their head.

Three details that are load-bearing rather than tidy:

- **An unreplaced placeholder is an error.** Left alone it reaches the SCL compiler as
  `{{stationNmae}}` and comes back as a syntax error in generated code, which is the least useful
  place to be told about a typo. All of them are reported at once, so three typos take one round
  trip.
- **A region tag alone on its line takes the whole line with it.** Otherwise every region leaves a
  blank line behind, and generated code nobody wants to read is generated code nobody checks.
- **Names are validated as SCL identifiers** when the specification is built. "Drill 1" would
  otherwise generate a block that does not compile, and the compiler would blame the generated
  code rather than the JSON. Accented letters are accepted: TIA allows them, and rejecting them
  would be inventing a rule the platform does not have.

### ExpandCellScl, and why it writes nothing

One new tool, and it is a read: it returns the SCL and touches no project. Writing it is `WriteScl`,
which is guarded, audited and takes a backup. So phase 2 added no new way to change anything, and
the agent can look at the generated code before any of it lands.

It also takes **no Openness gate**, deliberately: it reads two text files and does string work, so
queueing it behind a running compile would cost something and buy nothing.

### A third test project

`tests/TiaMcpServer.Spec.Test/`, 35 cases, no TIA Portal. The reason is the one that created the
second project: cell specifications and template expansion are text in and text out, and making
them wait for a portal would mean nobody could check the patterns on a laptop.

Not in `TiaMcpServer.Governance.Test` because that project holds one explicit test per safety rule
and its value comes from being exactly that list.

What that project cannot cover is whether the SCL compiles. `Test19CellPattern` does, in the TIA
suite. The split is worth stating: 35 tests say the text came out as intended, and 2 say the
patterns are correct.

### The cell runs (2026-08-21)

The item below that said "nothing has been downloaded and watched running" is closed. The
two-station cell is downloaded to PLCSIM Advanced, the CPU is in RUN, and **a numbered piece goes
through both stations** — asserted, not watched by hand. `Test20CellRuns`, 3/3.

What it took was tag access, which the server did not have: reading and writing a controller's tags
is how a downloaded program is observed, and note 14 of 2026-08-13 had correctly measured that it
was not independent of the download. The download has worked since 2026-08-17, so it was possible
now.

- `ListSimulationTags`, `ReadSimulationTags`, `WriteSimulationTag`. **55 tools**, up from 52.
- `ExpandCellScl` takes `includeEntryPoint`: the instance data block and a `Main` OB that calls it
  every scan. Off by default, because it replaces the project's `Main`.
- `spec/patterns/main.scl.tmpl`, the third pattern.

**The OB calls the instance with no parameters, and that is the whole design of that file.** Passing
constants would assign the inputs every scan, and a tag write would be overwritten before the next
call — the cell would be undrivable from outside, which is to say untestable.

Two things could not be known by reading and were settled by running:

1. **TIA accepts an `ORGANIZATION_BLOCK "Main"` generated from an SCL source**, and it replaces the
   project's own.
2. **PLCSIM exposes the whole instance data block, nested instances included**, as
   `DB_TwoStationDemo.Feeder.Step` — no quotes in the name, whatever SCL requires when writing it.

#### The mode may only be changed with the cell empty

Found by a test that tried the obvious thing: hold the piece in manual mode, then switch to
automatic and watch it finish. The second station faulted every time, with the piece in it.

`ModeAuto` and `ModeManual` are two bits, and two tag writes cannot land in the same scan. Between
them both hold the same value, and `FB_Station` treats `ModeAuto = ModeManual` as a wiring fault —
which is right, because two modes at once is one. Dropping `CellStart` first does not help: that
gates admission at the first station, and a handover to the second is not gated at all.

So this is not a test detail, it is a property of the pattern: **a mode change belongs to a stopped
cell, not to a running one.** An operator turning an Auto/Manual selector with a piece on the line
faults the station that piece is entering.

Three ways out, and the choice is the user's:

1. **Leave it and write it down** — what is done now. Does not touch the interface, which this
   document declares fixed.
2. **One `Mode : Int`** instead of two bits: one write, no intermediate state, impossible by
   construction. Changes `FB_Station`'s interface.
3. **Tolerate the ambiguity transiently**, keeping the last valid mode. Rejected: it would hide a
   genuinely miswired machine, which is what the check exists to catch.

#### The build without PLCSIM Advanced does not work, and the project claims it does

Measured on 2026-08-21 by building with `PlcSimApiPath` pointed at nothing. The comment in
`TiaMcpServer.csproj` says a machine without PLCSIM Advanced "still builds — the simulation tools
then report that the runtime is unavailable instead of failing to compile", and
`SimulationRuntime`'s remarks say the same. **Neither is true**, and it predates the tag work.

Two layers of it:

1. `StartInstance`, `StopInstance` and `PowerCycleInstance` delegate to `WithInstance`, whose
   non-PLCSIM overload takes `Action<object>`. The lambdas then call `.Run()`, `.Stop()` and
   `.OperatingState` on `object`, which does not compile.
2. Guarding those three is not enough. With the API absent, nearly every private member of
   `SimulationRuntime` becomes unreachable — `_logger`, `Execute`, `IsMissingRuntime`,
   `TransitionTimeoutMilliseconds` — and this repository runs the analysers as errors, so the
   build fails on IDE0051, IDE0052 and CA1823 instead.

So the fix is not a few `#if`s. It is either guarding every private member of that class, which
makes it unreadable, or turning specific analysers down for the configuration where the API is
absent, which is a build-level decision. **Attempted and reverted on 2026-08-21** rather than
smuggled into a feature commit; `SimulationRuntime.cs` is back to a one-line diff.

Worth doing, because the promise is load-bearing: it is what lets somebody work on the cell pattern
or the governance layer on a laptop with no PLCSIM licence.

### Still open in phase 2

- **The work steps are empty.** By design, but the coursework needs real actuation in them, and
  that is hardware-specific work rather than pattern work.
- **The mode selector question above** is a decision waiting, not a defect.
- **The no-PLCSIM build**, above. A real defect, scoped and not started.
- **MQTT**, the remaining piece of phase 8, is generated code rather than configuration and belongs
  in `spec/` the same way these do.
## Phase 1 — governance (2026-08-17)

The layer itself was written earlier the same day: mode gate, confirmation phrase, single-action
plans, deny-by-default whitelist, append-only audit trail, and `GuardedWrite` as the one path
through all of it. What was missing is what made it real — **the write tools did not use it.**

### The sixteen tools that now ask permission

| Family | Tools |
|---|---|
| Program | `WriteScl`, `ImportBlock`, `ImportType`, `ImportFromDocuments`, `ImportBlocksFromDocuments` |
| Compilation | `CompileSoftware` |
| Network | `CreateIoSystem`, `AssignDeviceToIoSystem` |
| Simulation | `CreateSimulationInstance`, `StartSimulationInstance`, `StopSimulationInstance`, `DeleteSimulationInstance` |
| Deployment | `DownloadToSimulation` |
| Project | `SaveProject`, `SaveAsProject`, `CloseProject` |

**`CompileSoftware` was left out at first and then put in, on the user's decision of 2026-08-18.**
The argument for leaving it out was that a compile is the verification half of the
generate-compile-fix loop, so gating it gates the diagnosis rather than the change. The argument
that won: a compile is what marks blocks consistent, and consistent blocks are what a controller
will accept. With real machines expected from October, a session whose policy says nothing about a
program must not be able to make that program's code downloadable. It costs nothing in Study Mode,
where a whitelisted target confirms itself, and no existing test changed behaviour — every compile
in the suite calls `Portal.CompileSoftware` directly rather than the MCP tool.

Exports, snapshots and `RetrieveProject` are not guarded: they write to disk, never to the project
or to a controller.

### The backup registry

The roadmap asked for this in one sentence: *a backup the caller can forget to ask for is not a
backup.* The parameter it replaced was mandatory, so nothing could be skipped — but the caller
chose the location, which meant nobody could enumerate what had been saved and an agent could put
it in a temp directory Windows would reap.

`WriteScl`, `CreateIoSystem` and `AssignDeviceToIoSystem` no longer take a `backupDirectory`. They
ask `IBackupRegistry` for one and are told: `.tia-mcp/backups/20260818-120000-WriteScl-PLC_0/`,
configurable with `--backups`. `ListBackups` is the new read tool that makes "listable" mean
something to the caller.

Two decisions worth knowing when reading it:

- **A manifest is written at allocation, before the export runs**, and records only what is true
  then — which tool, which target, when. It never claims the change succeeded; the audit trail is
  what says that. So a directory holding a manifest and no files is a write that was refused or
  that failed before exporting, and `ListBackups` reports it as `fileCount` 0 rather than hiding it.
- **The location is decided before the policy is consulted**, because the audit line has to name
  it. A refused change therefore leaves an empty backup directory. That is litter, not a lie, and
  it is visible as exactly what it is.

### Asynchronous jobs

Folded into phase 1 by the roadmap, for a measured reason: a download once blocked this project for
thirteen hours with no way to ask what it was doing.

`CompileSoftware` and `DownloadToSimulation` take `runAsJob`. With it they return a job id at once,
in their own response type with an empty payload and `outcome` `Running` in the metadata — the same
shape a change awaiting confirmation already used, and for the same reason: there is no result yet.
`GetJobStatus`, `ListJobs` and `CancelJob` are the three new read tools.

**The job runs the whole tool, guard included.** It does not reach past the guard and start the
Openness call: the audit records a change as applied when the work returns, so a job that let the
guard finish early would write a line claiming a compile had happened before it had.

**Cancellation only works before the work starts, and that is Openness rather than a shortcut.** A
compile and a download are blocking calls that accept no cancellation token and cannot be
interrupted. So a queued job cancels and never runs; a running one is reported as not cancellable.
Agreed with the user on 2026-08-18 in preference to a "stop waiting, let it run" cancellation,
which would have left work running inside TIA Portal that nobody could see the result of.

The `Queued -> Running` transition happens under the same lock `Cancel` takes, which is what makes
cancelling before the start reliable rather than a race. `IJobDispatcher` exists so the tests can
hold the work and assert that exactly: **no test in `JobStoreTests` sleeps**, because a test that
waits long enough to usually pass is one that eventually fails for no reason and gets deleted.

### McpServerWrites.cs

`McpServer.cs` went from 2908 lines to 2077, and the seventeen tools that change anything — the
sixteen guarded ones plus `ApplyChange` — now live in `McpServerWrites.cs`, 864 lines. A partial
class, not a separate type: the MCP SDK discovers tools by attribute on one `[McpServerToolType]`,
and these methods share the private service accessors with the read tools.

Still over the 300-line limit, both of them, and that is the roadmap's own scope: it asks that the
write tools move out, not that all 45 read tools be restructured. What the split buys is checkable
by eye — **`GuardedTool.Run` appears seventeen times in `McpServerWrites.cs` and zero times in
`McpServer.cs`**, so a write tool that forgot the guard, or that was written in the wrong file, now
shows up in a `grep` rather than in a machine.

### What reviewing the day's own work found

Asked whether all of this was correct, four answers were worth having rather than reassurance.
The third was found by the tests written for the second, within minutes of writing them.

**A job could report success for work that never happened.** `runAsJob` wrapped the whole tool,
guard included, and watched only for exceptions. But a refusal and a change awaiting confirmation
are *ordinary responses* — that is a deliberate rule of this layer — so the job saw no exception and
went to `Succeeded` while nothing had been compiled or downloaded. `StartAsJob` now passes the
response through `RequireApplied`, which throws when the guard's `outcome` key is present, and the
job lands on `Failed` carrying the reason. The metadata key is a constant on `GuardedTool` now,
because a literal in two files is what let the two drift apart in the first place.

In the default build only the refusal half of that was reachable, since Workshop Mode is compiled
out. That is the argument for fixing it now rather than later, not against.

**Nothing exercised the allowed path through the MCP layer.** Every write-tool test lived in
`Test16GuardedWrites`, under a policy that denies everything, and every other test in the suite
calls `Portal` directly. So the code between a tool and the portal — the backup registry it asks
for a location, the job store it hands long work to — had been written and never run.
`Test17WritesApplied` closes that: a write really leaves its previous state where `ListBackups`
finds it, a compile job really carries a result back to `GetJobStatus`, and cancelling a finished
job does not rewrite it.

**The test suite was not isolating that policy, and had not been all along.** The three new tests
failed on their first run with *no policy is configured for Study mode* — the deny-everything
container `Test16GuardedWrites` installs was still in place. MSTest runs `[ClassCleanup]` at the
end of the **assembly** by default, not the end of the class, so the restore never happened in
time. `[ClassCleanup(ClassCleanupBehavior.EndOfClass)]` fixes it.

That leak had been there since `Test16` was written, and nothing failed: every other test in the
suite calls `Portal` directly and never touches the container. It became visible the moment a test
went through the MCP layer on the allowed path — which is the hole those tests were written to
close, closing itself on the first run.

**And the suite was running in a different COM apartment than the server.** With isolation fixed,
the two `runAsJob` tests still failed, with *Cross-thread operation is not valid in Openness within
STA*. Measured directly rather than reasoned about, on 2026-08-18:

| Calling thread | Openness directly | From `Task.Run` |
|---|---|---|
| **STA** | works | **throws** |
| **MTA** | works | works |

Openness objects created in an STA apartment are thread-affine. Created in MTA they are not,
because every MTA thread shares one apartment. `Program.Main` has no `[STAThread]`, so **the server
runs MTA**; MSTest on .NET Framework defaults to **STA**, so the suite did not.

So the failure was the test environment, not the feature — and that is the worse finding of the two.
A suite in the wrong apartment can neither reproduce a real threading bug nor tolerate code that
hands work to a worker thread, which `ImportBlocksFromDocuments` has done since it was written.
`tests/TiaMcpServer.Test/tia.runsettings` pins the suite to MTA and the csproj points at it, so
`dotnet test` picks it up with no extra argument. The suite also got faster: 6 m 33 s against 8 m 16 s.

Four times in one day, code that nobody had executed turned out to be hiding a defect: the guard's
first real run, then the allowed path, then the suite's own isolation, then the apartment it ran in.
The lesson is not about the individual bugs.

### One Openness call at a time (`OpennessGate`)

Jobs introduced something that could not happen before: **two Openness calls overlapping.** The
transport is stdio, one request at a time, so nothing used to run concurrently.

Whether that was dangerous was measured rather than assumed, and the first two attempts were
confounded before the third answered it:

- A compile plus a read, concurrently: both succeeded. Says little on its own.
- Two compiles, timed: the pair took 279 ms against 7650 ms for one. Worthless — after the first
  compile the software is consistent and the second has nothing to do.
- **Two snapshot exports, which do the same work every time: both ran from 1 ms to ~1620 ms.**
  Had COM been marshalling them into one apartment, the second would have started when the first
  finished. It did not. **They really do run in parallel, and nothing serialises them.**

The suite had been doing this all along without anyone noticing: it runs 16-way parallel at method
level, so concurrent Openness calls happened in every run.

`OpennessGate` is a re-entrant process-wide lock, taken by every tool that reaches TIA Portal:
`using var openness = OpennessGate.Enter();` as the first statement, 35 tools, and
`OpennessGate.Run(...)` around the six Openness calls the asynchronous export tools hand to worker
threads.

Four decisions in it are worth knowing:

- **Re-entrant, or the first job deadlocks.** `runAsJob` hands `CompileSoftware` to a worker, which
  calls `CompileSoftware`, which takes the gate again on the same thread.
- **`GetJobStatus`, `ListJobs`, `CancelJob` and `ListBackups` must never take it.** If polling had
  to queue behind the compile it is polling, asynchronous jobs would be pointless.
- **In `CompileSoftware` and `DownloadToSimulation` the gate goes *after* the `runAsJob` hand-off.**
  Starting a job is supposed to return at once; taking the gate first would make it wait for the
  job already running.
- **It must not be held across an `await` that changes thread.** `Monitor` is owned by a thread, so
  the continuation would not own it. That is why the asynchronous tools gate each call rather than
  their whole body.

What it guarantees is **one Openness call at a time, not one logical operation.** A bulk export makes
many calls and a compile can land between two of them. Holding the gate across a whole batch would
block every other request for minutes, which is a worse trade for a read.

#### Why the property throws

The gate would be a convention, and conventions rot: a tool that forgot it would work perfectly
until the day a job happened to be running, and the failure would be a damaged project rather than
an exception. So **`McpServer.Portal` refuses to hand out the portal unless the gate is held.** Every
tool reaches TIA Portal through that property, which makes it the only place the omission can be
caught at all — and it is caught on the first call, in the suite.

That needs a `CA1065` suppression, since a getter must not throw. It is suppressed at that one
property with the reason written beside it. The alternative was making it a method, which would have
put `RequirePortal()` in front of fifty-four call sites to satisfy a rule about accidental throws.

#### MTA is now declared rather than inherited

`Main` is marked `[MTAThread]` and calls `RequireMultiThreadedApartment`, which refuses to start
otherwise. A console entry point is MTA by default, so this was true by accident, and the accident
was load-bearing: in an STA apartment every background Openness call throws. Saying it out loud
means nobody removes it by adding an attribute for an unrelated reason, and a future HTTP transport
fails at startup with a reason instead of failing inside a job.


### Checking the deliverables one by one

Every file the roadmap's phase 1 table names exists, and `ApplyChange`, `GetOperationMode` and
`McpServerWrites.cs` with it. Two of the checks are worth recording because the answer was not the
one expected:

- **"Wildcards rejected in the Workshop section" is implemented and tested**, but in `ModeRules`
  rather than `WritePolicyFile` where it was looked for first. `WorkshopRules_WithAWildcard_AreRefusedWhenLoaded` asserts it.
- **The supervision requirement was missing from `README.md` and `CLAUDE.md`.** Phase 1 asks for the
  security model documented in both "including the supervision requirement", and it was only in
  `ROADMAP.md`. Now in all three. It is the one rule here that no software can enforce — a
  whitelist, an audit trail and a confirmation phrase are all bypassed by a person in a hurry who is
  alone in a room with a machine — so of everything in this phase it is the one that most needed to
  be where people actually read it.

**The one deliverable that differs from the roadmap text** is the audit trail: JSONL behind
`IAuditTrail`, not SQLite. Deliberate and recorded above; phase 3 swaps it when the dashboard needs
real queries.

### Known and accepted, not fixed

Named here so nobody has to rediscover them:

- **`McpServer` is a static service locator, and this work added to it** — `Backups`, `JobStore`,
  and two more singletons in `Fallback`. `CLAUDE.md` bans mutable static state, and this is the
  reason `Test16GuardedWrites` has to swap a global container and be `[DoNotParallelize]`.
- **`Portal.cs` is 3558 lines** against a 300-line limit. That, not `McpServer.cs`, is the file
  that will hurt. `Responses.cs` is at 468.
- **A backup directory is allocated before the policy is consulted**, because the audit line has
  to name it, so a caller with no policy can create empty directories in a loop. Visible litter
  rather than a lie, and fine for a study session; not a permanent answer.
- **The gate serialises the test suite**, which runs 16-way parallel at method level. Run times
  since then have ranged 5 to 8 minutes against 6 m 33 s before, so the cost is inside the noise —
  and it means the suite had been making concurrent Openness calls in every run until today.

None of these were folded into this diff on purpose: they are a refactoring phase 1 did not ask
for, and adding it here would make the diff unreviewable exactly when the point is to review it.

### The shape a refusal takes

`GuardedTool.Run` is the seam. It takes the request, the work as a lambda, and a factory for an
empty response. The work runs only if the guard allows it; otherwise the caller gets the same
response type with `success` false, the reason in `Message`, and `outcome` in the metadata.

A refusal is a **response, not an exception**, and that is not taste: thrown, it would reach the
caller through the portal layer's decoration point as an operation failure — something to retry —
instead of a decision to respect.

A change awaiting confirmation loses its typed payload, and that is inherent: the work runs later
from `ApplyChange`, which reports it as text. It costs nothing in Study Mode, where whitelisted
changes confirm themselves.

### Targets, and why they are built in one place

A policy file is edited by a person, so the names in it have to be predictable. `ChangeTarget`
builds all of them:

- `PLC_0/Blocks/FB_Station` — a place in the project tree
- `simulation/Station_1` — a virtual controller, prefixed because it is not in the project and a
  rule about a PLC named `Station_1` must not govern an instance that shares the name
- `project` — save, save-as and close, which act on the project rather than on anything in it

### Three defects found on the way

1. **`AuditEntry.BackupPath` was always empty.** `ChangeRequest` had nowhere to put it, so the
   field that answers "where did the previous state go" never answered. `ChangeRequest.WithBackup`
   returns a copy carrying it — a copy rather than a setter, because a request that can be edited
   after a decision was taken about it describes something other than what was decided.
2. **The policy file could not carry comments.** Strict JSON is the wrong dialect for a file whose
   whole purpose is a decision someone took: the reason a target is listed belongs next to the
   target, and a policy that refused to load over a comment would be edited by deleting the reason.
   `JsonCommentHandling.Skip` now.
3. **`CloseProject` read `Portal.IsLocalSession` after closing**, to decide what to call the thing
   it had just closed. Pre-existing, and only visible once the method was pulled apart.

### The test that closes the gap this session opened

`Test16GuardedWrites` runs every guarded tool under a **policy file that does not exist** and
asserts each is refused. It needs no TIA Portal work, because a refused change never reaches the
Openness API — which is the property being asserted.

It exists because of a specific hole: **a write tool that forgot to ask the guard would pass every
other test in the suite**, since the rest run under a policy that allows what they do. It is also
the one test in the suite marked `[DoNotParallelize]`: it swaps the container every MCP tool
resolves from, and overlapping with another class would refuse that class's writes for reasons it
could never explain.

The suite now wires itself the way `Program` does — a real container with the governance layer in
it, reading a real `assets/policy.json` — rather than setting `McpServer.Portal` and hoping. A
suite that bypassed the governance layer would be testing a server nobody runs.

### Still open in phase 1

The three deliverables the roadmap named and the guard work had not touched are now done: the
backup registry, asynchronous jobs, and the write tools split out of `McpServer.cs`. Each has its
own section below. What remains:

- `DownloadPasswordConfiguration`, which Workshop Mode will need.
- The audit trail is JSONL behind `IAuditTrail`. Phase 3 swaps it for SQLite when the Workshop gate
  needs real queries. Deliberate: the roadmap's table says SQLite, and this is the one place the
  implementation knowingly differs from it.
- Nothing enforces that a *future* write tool is added to `Test16GuardedWrites`. The rule is
  written in `CLAUDE.md`; it is not checkable by the compiler.

Workshop Mode itself is **not** open work: by the decision of 2026-08-17 it is written last, after
every other phase, so the default build making it unreachable is the finished state, not a gap.

## The instance was never there (2026-08-17)

Everything `Test11Download` had reported since August — `Connect to module PLC_0 failed`,
`IsConfigured=False`, empty device scans, pings that answered on one run and timed out on the
next — was one fact wearing different disguises: **the virtual controller no longer existed.**

Measured directly, with nothing touching the controller between checks:

```
straight after create:      present, state=Stop, ips=[0.0.0.0]
after 15000 ms idle:        GONE
```

`SimulationRuntime` wrapped every operation in `using (var instance = Open(name))`. Releasing
the last handle unregisters the controller. **The handle is the lifetime.**

This also settles the question that cost six twenty-minute cycles in August: *why does it work
in the GUI?* Because the PLCSIM Advanced GUI keeps its own handle open. The manual download
was not doing anything different — it was talking to a controller that still existed.

`CA2000` had correctly flagged `IInstance` as disposable, and the conclusion drawn from it —
dispose immediately — was the opposite of what this API requires. The analyzer was right about
the fact and the reasoning from it was wrong.

### The same defect, worse, in the MCP layer

`McpServer` built `new SimulationRuntime(Logger)` inside each of five tool methods. With the
correct ownership model that is a production bug the test suite could never have caught: an
agent calling `CreateSimulationInstance` and then `DownloadToSimulation` would have lost the
controller between the two calls. `SimulationRuntime` is now a DI singleton, reached through
`McpServer.Simulation`.

Making `SimulationRuntime` implement `IDisposable` is what surfaced this: `CA2000` immediately
named all five sites. `TreatWarningsAsErrors` paid for itself in one build.

### What is verified now, and what is not

| Fact | Value |
|---|---|
| Controller survives while held | ✅ four checkpoints over 30 s |
| `Configuration.IsConfigured` | ✅ `True`, since `ApplyConfiguration` is called |
| `ping 192.168.0.1` | ✅ answered on attempt 1 |
| `tcp 192.168.0.1:102` (ISO-TCP) | ✅ connected |
| Device discovery | ✅ `'Accessible device' at 192.168.0.1 (MAC 02-C0-A8-00-64-00, S7-1500 (PLCSIM))` |
| `DownloadProvider.Download` | ❌ still `Connect to module PLC_0 failed.` |

### Ruled out, so nobody re-derives them

- **Network mode.** Already `TCPIPSingleAdapter`.
- **Adapter address.** `192.168.0.100/24`, manual, persistent.
- **Waiting longer.** 8 pings over 16 s changed nothing.
- **Test parallelism.** Fails identically in a single-test run.
- **Windows Firewall.** The PLCSIM adapter sits on a `Public` profile with no PLCSIM or TIA
  rules, which looked damning and is documented by Siemens as a cause. It is not this one:
  `tcp 102: connected` once a controller was actually alive. **The earlier `timed out` had been
  measured against a controller that no longer existed.** No firewall holes were opened on the
  strength of a false lead, which is the only reason that matters.

### Do not pass a discovered device to `Download`

`ConfigurationAccessibleDevice` is the third implementer of `IConfiguration`, it is what the
download dialog lists, and passing it to `Download` **kills the process**. Not an exception,
not a failed result: the test host dies after roughly 28 seconds and the run reports
`AggregateException` with no message, including for tests that never started. Reverted, and the
reason is commented at the call site so the next person does not re-derive it.

Method note, because it cost three runs: the lease and the download target were changed in the
same batch, so when it broke there was no telling which. The lease had been correct all along.
This is the rule from August — change one variable at a time — broken again on the same day it
was quoted. Having it written down does not prevent it; measuring does.

### RESOLVED — the download works, and it was six faults, not one

`Test11Download` **5/5, twice in a row**, 1 m 42 s and 1 m 44 s. The program compiles, downloads
to a PLCSIM Advanced virtual controller, and the controller reaches RUN. **Phase 0 is closed and
the loop is closed.**

Whole suite: **103 cases, 99 passing, 4 skipped, 0 failing**, 5 m 4 s, 0 warnings. The suite went
from 83 cases with the download failing to 103 with it passing. The fourth skip is new and
deliberate — see "Still open".

It was never one cause. It was six, in series, each hiding the next — which is exactly why August
was so demoralising: every correct fix still failed, because another fault waited underneath.
Testing a hypothesis and seeing it fail did not mean the hypothesis was wrong.

| # | Fault | Fix |
|---|---|---|
| 1 | A controller stays registered only while a handle to it is open; `SimulationRuntime` opened and closed one per call, so controllers vanished within 15 s | Hold the handle for the controller's lifetime |
| 2 | `ApplyConfiguration` was never called, so `IsConfigured` stayed false | Apply the connection before downloading |
| 3 | Connection and target address are separate arguments | Use the five-argument `Download` overload |
| 4 | `UserManagementDownload` had no answer in the table, and Openness discards the message of anything a delegate throws | Answer it; record the prompt type before throwing |
| 5 | `IsSimulationDuringBlockCompilationEnabled` was false, so blocks compiled unsimulatable | `EnableSimulationSupport()` before compiling |
| 6 | The instance was `CPU1500_Unspecified`; text libraries are tied to device identity and failed with `InvalidAID` | Create the instance as the project's CPU (`CPU1511`) |

Fault 6 is the one that hid longest, because **the hardware configuration downloads successfully
against an unspecified controller**. Seeing `[Success] Hardware configuration` made the target
look correct while the software half failed for a reason that had nothing to do with the network.

### What actually unblocked it: fixing the diagnostics first

None of the six were found by reasoning. Each appeared once the failure could be read:

- `PortalException` was `[Serializable]` with **no deserialization constructor**, so every
  exception crossing an app domain — MSTest, the Openness callback layer — was replaced by a
  `SerializationException` about a missing constructor. The message naming the unanswered prompt
  was being destroyed in transit.
- Unanswered prompts are now recorded before being thrown, because Openness keeps only the type
  of a delegate exception and drops its message.
- Assertions printed `Errors`, the filtered view — error severity **and** non-empty description.
  Right for feeding a fix loop, useless as the only output: twice a failing download printed a
  blank list and said nothing. There is now a `Describe(report)` helper that prints everything.

That last one was written, identified, and then **repeated half an hour later** in a new
assertion, by copying the existing pattern. Diagnostic traps propagate by imitation, which is why
the fix was a named helper rather than an edited line.

### Ruled out by measurement, so nobody re-derives them

Network mode, adapter address, waiting longer, test parallelism, Windows Firewall
(`tcp 102: connected` once a controller was actually alive), the PLCSIM licence
(`LicenseStatus=OK`), `EnableLegacyCommunication`, and the fixture's own protection settings —
a project created from scratch failed identically until the six faults above were fixed.

Two dead ends worth naming:

- **Passing a `ConfigurationAccessibleDevice` to `Download` kills the process.** Not an
  exception, not an error result: the host dies after ~28 s and reports nothing.
- **`AlarmTextLibrariesDownload` must be `ConsistentDownload`.** `NoAction` looks like the safe
  skip and makes the hardware configuration itself fail to load (`0013 -32 0 0`), because the text
  libraries are part of it.

### New capabilities that came out of it

`Portal.CreateProject`, `Portal.AddDevice`, `Portal.CompileHardware`,
`Portal.EnableSimulationSupport`, `Portal.IsSimulationSupportEnabled`,
`Portal.DescribeSimulationConnection`, `SimulationRuntime.PowerCycleInstance`,
`SimulationRuntime.CreateInstance(name, cpuType)`, and `LicenseStatus` on
`SimulationInstanceInfo`.

`CompileSoftware` compiling only the program was a real defect: any change invalidating the
hardware configuration left a stale one that the download rejected with an error blaming the
target rather than the project.

### Still open

- **A project created from scratch cannot compile its hardware**: V20 demands a password for
  confidential PLC configuration data, and Openness exposes nothing for it — no type or member
  matching `Confidential`. `Test15MinimalFixture` therefore builds and addresses a CPU but cannot
  download to it. The fixture stays `TestProject1` for now.
- `DownloadPasswordConfiguration` is still unimplemented, which Workshop Mode will need.

### Superseded: the fixture protection theory

`TestProject1`'s CPU — a **CPU 1511-1 PN** — has its access level set to
**"No access (complete protection)"**: *"TIA Portal users and HMI applications will not have
access to any functions."* A download against that fails at connection time, and TIA reports it
as `Connect to module failed`, which is the same message it uses for "I cannot find you". The
API cannot tell the two apart.

This is a setting of the inherited fixture, not of this machine: nothing to do with the licence
(`LicenseStatus=OK`, measured) or the network (all measured good).

**Attempted and inconclusive.** Setting `Access control configuration` to `Disable access
control`, recompiling and re-archiving did **not** change the outcome. But the `Access level`
table still showed `No access` selected and greyed throughout, so it is unknown whether the
protection was actually cleared. The hypothesis is untested, not disproven.

To test it properly the level itself has to change: `Enable access control` →
`Use access control via access levels` → `Full access (no protection)`. That checkbox is the one
that makes the level table editable, and it is greyed out while access control is disabled.

### Two candidate next steps

1. **Finish the access-level change** as above, recompile, re-archive.
2. **Build a minimal fixture instead.** A fresh project with one CPU 1511-1 PN, one OB and the
   PROFINET interface at 192.168.0.1 sidesteps every inherited setting at once, and gives a test
   bench whose configuration is understood rather than archaeology. Probably the better use of
   an hour.

Also disproven along the way: the CPU-type theory. Siemens documents creating the instance as an
*unspecified* CPU 1500 as the normal workflow — the download is what specifies the hardware — so
`cpu=CPU1500_Unspecified` is correct and not the difference it looked like.

Openness V20 exposes **no protection settings at all**: `SupportSimulation`, `ProtectionLevel`
and three other candidate names all return `EngineeringNotSupportedException` on the CPU device
item, and `PlcSoftware` exposes only `Name`. `ProtectionLevel` was probed as a control precisely
because it certainly exists in the GUI. So this cannot be fixed in code — it is a project
setting, and it belongs in the install documentation.

### Archiving writes somewhere else

TIA Portal's `Archive...` saves to `Documents\Automation\` by default, not next to the project.
The first attempt at this test ran against the August fixture because the asset had not actually
been replaced — caught only by checking `LastWriteTime` before running. Same rule as ever: verify
the effect where the failure happens, not where the change was made.

## Goal

An MCP server that lets a **coding agent** generate, verify and deploy PLC code — first for the
final project of the CFGS in Industrial Automation and Robotics (**coordination of 4 stations**:
palletizing, plotting, counting, robots), and then for every project of the degree after it.

The four-station cell is the first client of this tool, not its purpose. Anything that only makes
sense for that cell belongs in `spec/` as data, never in the server. See phase 7.

Deadline for the first client: **six weeks** from 2026-08-12 → target ~2026-09-25 (start of classes).

## Verified environment (2026-08-12)

| Component | Status |
|---|---|
| TIA Portal V20 | Installed (`TIAP20`) |
| TIA Portal V12 | Installed (`TIAP12`, legacy) |
| Openness PublicAPI | V17, V18, V19, V20 in `C:\Program Files\Siemens\Automation\Portal V20\PublicAPI\` |
| PLCSIM Advanced | Installed (`PLCSIMADV`) |
| PLCSIM V20 | Installed |
| WinCC Unified | Installed |
| .NET | `C:\Program Files\dotnet\dotnet.exe` |
| Node.js | v24.15.0 |
| Git | 2.55.0.windows.4 |

### Checks on 2026-08-12

- ✅ .NET Framework **4.8.1** (release 533509) — enough for the 4.8 target
- ✅ The local group `Siemens TIA Openness` **exists** on the machine
- ✅ The session token includes `MANUELA\Siemens TIA Engineer` **and**
  `MANUELA\Siemens TIA Openness` (re-login done)
- ✅ `TiaPortalLocation` = `C:\Program Files\Siemens\Automation\Portal V20` (process and user)
- ✅ External application whitelist cleared: `Test1Portal` genuinely connects

### Build tooling — RESOLVED

Verified 2026-08-12 (afternoon): there is still **only .NET SDK 8.0.405**, no Visual Studio,
no Build Tools, no MSBuild, no NuGet CLI. **None of them are needed.**

The previous session misdiagnosed the project. `src/TiaMcpServer/TiaMcpServer.csproj` is
**SDK-style with `PackageReference`**, not legacy. The `packages.config` sitting next to it
is a stale leftover from history: MSBuild does not read it and its versions no longer match
the csproj (e.g. `ModelContextProtocol` 0.2.0-preview.1 vs 0.3.0-preview.4). Ignore it.

Verified build of the whole solution:

```powershell
dotnet build "..\repos\tiaportal-mcp\TiaMcpServer.sln" -c Debug
# Build succeeded. 0 Warning(s). 0 Error(s).
```

The Siemens resolver locates the assemblies correctly:
`Resolve Siemens.Engineering assemblies for TIA Portal V20.0 from ...\PublicAPI\V20`.

Outputs: `src/TiaMcpServer/bin/Debug/net48/TiaMcpServer.exe` and
`tests/TiaMcpServer.Test/bin/Debug/net48/TiaMcpServer.Test.dll`.

### The inherited tests — revived

They used to be dead: `Settings.cs` pinned every one of them to absolute paths under
`D:\Siemens\...` that existed only on the original author's machine. Six of the eight test
classes could not run anywhere else.

`Settings.cs` now contains **no filesystem paths at all**. What remains are paths *inside* the
project (`PLC_0`, `Group1/PLC_1`, …), which belong to the fixture rather than to a machine, and
stay `const` because `[DataRow]` accepts only compile-time constants. The project itself is built
at run time: `AssemblyHooks` retrieves `assets/TestProject1.zap20` once per run and publishes the
resulting path.

**66 tests, 63 passing, 3 skipped, 0 failing, in 2 m 12 s.** No orphan process, working directory
removed.

Three things worth knowing about how they were revived:

- **Several of them asserted nothing.** `Assert.IsNotNull(success)` on a `bool` can never fail, so
  those tests passed by construction. They now check something real: that the project tree names
  `PLC_0`, that the software tree names `Main`, that an empty result is an empty list and not null.
- **The multiuser session tests are skipped, not faked.** A local session is an `.alsNN` produced
  by a TIA Portal Multiuser server; no such asset ships here and one cannot be synthesised
  offline. They carry `[Ignore]` with that reason rather than being deleted, because a deleted
  test stops recording that the surface is uncovered. `GetSessions` with no session open is a real
  test and does run.
- **Block and type paths come from a snapshot that was actually inspected**, not from what the
  upstream fixture assumed. The import tests are round trips — export first, then import what was
  exported — so they cannot fail on a fixture document that the installed TIA version rejects.

`Common.cs` and `Helper.cs` were left unused by this and were deleted.

## Upstream defects found on first connect (2026-08-12)

All three came out of the first real `Connect`. They are debt we inherit unless we fix them.

### 1. `Test1Portal` leaves TIA Portal orphaned

Confirmed: after `dotnet test`, `Siemens.Automation.Portal` was still alive (2 GB of RAM,
window open), holding the licence.

MSTest instantiates the test class **once per method**, so the `_portal` field is not shared
between `Test_101` and `Test_102`:

- `Test_101_ConnectPortal` calls `new TiaPortal(TiaPortalMode.WithUserInterface)`
  (`Portal.cs:161`) and **never releases it** → orphan process.
- `Test_102_DisconnectPortal` runs on a fresh instance whose inner `_portal` is `null`.
  `_portal?.Dispose()` does nothing and returns `true`. **It passes green without
  disconnecting anything: a false positive**, and its 1 ms duration gives it away.
- `Test_103_IsConnected` does connect and release, but since a portal was already running it
  takes the `TiaPortal.GetProcesses().Any()` branch → `Attach()` (`Portal.cs:143`).
  **`Dispose()` on an *attached* portal only detaches; it does not close the process.**
  Only whoever created it with `new` closes it. Hence 503 ms versus the 46 s of a real start.

`AssemblyHooks.cs` has an **empty** `[AssemblyCleanup]`: that is exactly where the portal
created by the suite should die.

### 2. `ConnectPortal` opens TIA Portal with a user interface

`Portal.cs:161` forces `TiaPortalMode.WithUserInterface`, with no option. For an MCP server
running in the background the sensible default is `WithoutUserInterface`: it starts much
faster and does not steal focus. It must be configurable.

### 3. Swallowed exceptions

`ConnectPortal` (`Portal.cs:165`) does `catch (Exception) { return false; }` and
`DisconnectPortal` (`Portal.cs:190`) has a `catch` containing only a comment. Both violate
"never an empty `catch`, never swallow an exception" from CLAUDE.md, and they make it
impossible to know *why* a connection failed — which is the most common diagnostic in
Openness. They must map to `PortalException` with a `PortalErrorCode` per `docs/error-model.md`.

### Fixes applied (2026-08-12)

Branch `fix/portal-lifecycle-and-errors` in `repos/tiaportal-mcp`, kept separate so it can be
offered upstream as a pull request.

| Defect | Fix |
|---|---|
| 1 — orphan portal, false positive | `Test1Portal` gets a `[TestCleanup]` that disposes the portal of every test. `Test_102` now connects before disconnecting, so it can no longer pass without a connection. `Test_103` became an honest assertion: a fresh `Portal` reports no connection. |
| 2 — forced user interface | `ConnectPortal(bool withUserInterface = false)`. The default is now `TiaPortalMode.WithoutUserInterface`. |
| 3 — swallowed exceptions | `ConnectPortal` and `DisconnectPortal` map failures to `PortalException` with the new `PortalErrorCode.ConnectFailed`, decorated and logged at the single catch point. `Portal.Dispose()` still never throws — that would mask the caller's original exception — but it logs instead of swallowing silently. |

`AssemblyHooks.AssemblyCleanup` was left empty **on purpose**, with a comment explaining why:
`TiaPortal.GetProcesses()` cannot distinguish an instance started by the suite from one the
developer opened by hand, so killing processes from there would close the user's own TIA Portal.

Known wart: `ConnectPortal`/`DisconnectPortal` now always return `true` or throw, which makes
the `bool` return vestigial and leaves an unreachable `else` in `McpServer.Connect`. Kept for
now to hold the upstream diff to a reviewable size; collapse it to `void` when we fork.

## Phase 2 — in progress

Verified by grep: upstream had **no `Retrieve`/`ArchiveProject` support**, so there was no way to
get from `TestProject1.zap20` to an openable `.ap20` through the existing 30 tools.

### `RetrieveProject` — done

Added to the `Portal` layer, over `ProjectComposition.Retrieve(FileInfo, DirectoryInfo)`.
Signature confirmed by reflecting over the real `Siemens.Engineering.dll`, not assumed.

- Guard clauses map to `InvalidParams` / `InvalidState` / `NotFound`; failures decorate and
  rethrow as `PortalException` with `PortalErrorCode.RetrieveFailed` at the single catch point.
- **Refuses to overwrite** an existing target directory, per the backup-before-write rule.
- Uses `Retrieve`, deliberately **not** `RetrieveWithUpgrade`: the latter rewrites a project
  from an older TIA version irreversibly. Keeping the non-destructive default is documented
  in the code.
- `Test6Retrieve`: happy path plus two error cases. 3/3 passing in 33 s against the real
  archive, no orphan process left, temp directory cleaned up.

Side fix, required by our own CLAUDE.md: the sample archive is now copied next to the test
assembly and resolved through `AppDomain.CurrentDomain.BaseDirectory`, so
`Settings.Project1ArchivePath` is no longer an absolute `D:\` path that only existed on the
original author's machine.

## The fork (2026-08-12)

`src/` and `tests/` are no longer empty: the upstream code now lives in **this** repository,
with `LICENSE.txt` carried over as MIT attribution requires. Done before writing the bulk
export, so that work does not have to be written twice.

### What forking cost

Building the inherited code under our own `Directory.Build.props`
(`TreatWarningsAsErrors` + `AnalysisLevel latest-all`) produced **1581 errors**. Getting to
zero was not a matter of formatting.

**Analyzers switched off with a written reason** (they contradict decisions we had already
taken, so obeying them would have made the code worse):

| Rule | Count | Why it is off |
|---|---|---|
| `IDE0008` (`var` → explicit type) | 522 | Demoted to a suggestion. CLAUDE.md asks for judgement about when a type is obvious; the analyzer cannot make that call and forcing explicit types everywhere lengthens code without clarifying it. |
| `CA1848` (LoggerMessage delegates) | 212 | A hot-path optimisation. Every log here wraps a TIA Portal call that takes seconds, so the allocation is irrelevant and the ceremony hurts readability. |
| `CA1031` (catch general Exception) | 88 | Our error model **requires** a single `catch (Exception)` per public portal method to decorate and rethrow. The rule that matters, "never swallow", is enforced by `RCS1075` instead. |

**Real findings, fixed rather than suppressed:**

- `CA1001` — `Portal` held a disposable `TiaPortal` field but was not `IDisposable`. This is the
  repository's number-one domain rule and the analyzer caught it. `Portal` now implements the
  full dispose pattern with a `_isDisposed` guard.
- `IDE0005` in `Responses.cs` — an unused `using Siemens.Engineering;` **in the MCP layer**,
  which violates the dependency rule. Removing it makes that boundary real rather than nominal.
- `IDE0051` — `McpServer.BuildBlockPathSuggestion` was dead code; the logic had been inlined
  into the catch block. Deleted.
- `CA2237` — `PortalException` is now `[Serializable]`.
- The hardcoded `HintPath` into `C:\Program Files (x86)\Reference Assemblies\...` for
  `System.Management` is gone; the reference resolves from the targeting pack.

### Remaining debt — the ledgers

The rest is tracked as an **explicit, shrinking list** of `NoWarn` codes in
`src/TiaMcpServer/TiaMcpServer.csproj` and `tests/TiaMcpServer.Test/TiaMcpServer.Test.csproj`,
each with its count and reason, rather than by turning strictness off. When an area is cleaned,
delete its code from the ledger and the analyzer starts guarding it again.

Largest items: `CS1591` (424 public members without XML doc), `CA2254` (94 non-static log
templates), `CA1062` (56 unvalidated public arguments).

**One entry deserves attention:** `CA1001`/`CA2000` are suppressed in the test project because
the six inherited test classes (`Test2ProjectSession`, `Test21Project`, `Test22Session`,
`Test3Devices`, `Test4Software`, `Test5McpServer`) each hold a `Portal` and never dispose it —
**the same orphan-process leak that was fixed in `Test1Portal`**. They cannot run at all today
because `Settings.cs` points them at absolute `D:\` paths, so both problems get fixed together.

### Bulk export to text — done

`SourceSnapshotExporter`, a collaborator rather than more code in `Portal.cs`, which is already
102 KB. Reached through `Portal.ExportSourceSnapshot(softwarePath, targetDirectory, ct)`.

This is **not** upstream's `ExportBlock`. That writes SimaticML XML: faithful, enormous,
unreadable in a diff. Here blocks go through `PlcExternalSourceSystemGroup.GenerateSource`, which
produces the real SCL / DB / STL text — the whole point of putting a project in Git. Layout:

```
snapshot/
  blocks/<Group>/<Subgroup>/Name.scl|.db|.awl
  types/<Group>/Name.udt
  tags/<Group>/Name.xml
```

`SnapshotResult` reports four lists — `Exported`, `Inconsistent`, `Unsupported`, `Failed` — because
a snapshot is legitimately partial and failing the whole export over one block would make the
operation useless.

**The limitation that matters: LAD, FBD and GRAPH have no text form.** They exist only as
SimaticML. A text snapshot therefore never describes a program that contains graphical blocks.
This is reported in `Unsupported`, not hidden. Measured against `TestProject1`, the snapshot
produced 8 files and left out 5 LAD blocks — **including `Main`, the main OB**. For our own
four-station cell this is fine, since we already decided to generate SCL, but it means a snapshot
is not a backup and must never be treated as one.

Verified by inspecting real output, not only by tests going green:

```
blocks/1_Tests/FC_Block_1.scl                              types/Common/CarrierRegister/*.udt (4)
blocks/1_Tests/DB_Block_1.db                               tags/Standard-Variablentabelle.xml
blocks/Common/CarrierRegister/GLOBAL_POSITIONING.db
```

The generated `.scl` is genuine readable source (`FUNCTION "FC_Block_1" : Void … END_FUNCTION`),
and the group hierarchy is mirrored as folders.

Two improvements over `repos/TiaExportBlocks/Program.cs`, the reference for this phase:

1. It **never recursed into type user groups**, so UDTs filed in subgroups were silently missing
   from its exports. Confirmed by reflection that `PlcTypeGroup` exposes `Groups`, and recursed.
   On `TestProject1` this is the difference between 4 UDTs and 0.
2. Added a `CancellationToken`, checked between items. A bulk export is exactly what CLAUDE.md
   requires to be cancellable.

`Test7Snapshot`: 4/4 passing in 38 s, happy path plus tag-table coverage plus two error cases.

### Exposed as MCP tools

Both new operations are reachable by the LLM, taking the server from 30 tools to 32:

- `RetrieveProject(archivePath, targetDirectory)`
- `ExportSourceSnapshot(softwarePath, targetDirectory)`

The tool description states the LAD limitation, and the response message repeats it whenever a
snapshot is partial. A caller that never reads `Unsupported` still cannot mistake a partial
snapshot for a complete one.

Error mapping is centralised in a small `ToMcpException` helper rather than the copy-pasted
`switch` upstream repeats per tool. Missing paths and invalid state map to `InvalidParams`, so a
caller's mistake is never reported as an `InternalError`.

The two new response objects are **immutable**, as CLAUDE.md requires. The 30 inherited ones
still carry public setters; converting them is a separate change, since doing two of thirty makes
`Responses.cs` inconsistent for no gain.

### A fourth defect, found by the MCP tests

Wiring the tools up made `Test8McpSnapshot` fail in cleanup with a sharing violation on
`PEData.idx`: TIA Portal still held the retrieved project directory.

The cause was `DisconnectPortal` setting `_project = null` without closing the project. Until a
project is closed, TIA Portal keeps file handles inside its directory, and disposing the portal
does not release them in time. `Portal.Dispose()` did close the project, which is why
`Test7Snapshot` passed and the MCP tests did not.

The naive fix — always close the project on disconnect — would be **destructive**: when we merely
attached to a TIA Portal the user started, closing their project is not ours to do. So the
ownership distinction noted earlier is now modelled. `_ownsPortalProcess` is set when
`ConnectPortal` calls `new TiaPortal(...)` and cleared when it attaches, and
`ReleaseProjectIfOwned` closes the project only for a portal we started.

This also explains the test structure: one portal per class rather than per test. A portal does
not die the moment it is disposed, so a per-test connect/disconnect cycle makes the next test
attach to the previous, still-closing process — and an attached portal correctly refuses to close
the project, locking the directory. `ClassCleanup` deletes best-effort for the same reason.

### Next in phase 2

1. Decide what lands in `export/` and whether a snapshot is committed automatically.
2. Consider a companion XML export for the LAD blocks, so a snapshot can be complete even if
   half of it is not human-readable.
3. Remove `CA1001`/`CA2000` from the test project's NoWarn ledger. They were suppressed because
   the inherited test classes each held a `Portal` and never disposed it; none of them owns a
   portal any more, so the rules should be armed again and the ledger should shrink.

Do not extract to `D:\`: only 2.3 GB free. The tests use a fresh directory under `%TEMP%`.

## Phase 3 — the closed loop

The half of the project that reading a project cannot provide. `WriteScl` and a repaired
`CompileSoftware` mean the server can now generate code, compile it, and explain the failure.

### `CompileSoftware` was losing the answer

The tool interpolated the Openness `CompilerResult` into a string, so a failed build reported the
object's type name and nothing else. Compiling from an agent was pointless: the caller could tell
*that* it failed and never *why*.

`CompileSoftware` now returns a `CompilationReport` of our own, which also removes an Openness
type that was crossing into the MCP layer against the dependency rule. A failed compile is a
normal return value, not an exception — the errors are the answer the caller asked for.

The messages arrive as a **tree**: the device holds messages for its software, which hold messages
per block, which hold the real diagnostics. Only leaves carry a description and only branches
carry a path, so flattening from either side alone produces nothing usable.
`CompilerResultReader` walks the tree joining parent names, which turns this:

```
CompilerResult
```

into this:

```
Error: PLC_0/Program blocks/FC_Inspect (FC2)/1 — Tag #NoSuchVariable not defined.
Error: PLC_0/Program blocks/FC_Inspect (FC2)/1 — Tag "AlsoMissing" not defined.
```

`Errors` also drops messages with no description. TIA marks every branch with the worst severity
beneath it, so one bad line yields three empty "Error" entries — for the device, the folder and
the block — that bury the two lines naming the problem. This was only visible by reading real
output; all seven tests passed either way.

### `WriteScl`

Openness has no "create a block from this text". The only route is to write the text to a file,
register it as an external source, and generate blocks from it. Three things worth knowing, all
commented at the point they matter:

- The external source is a real object that **stays in the project tree**, so it is deleted after
  generating. Otherwise every generation leaves another entry behind.
- Generation reports failure by **producing nothing**, not by throwing. An empty result is the
  error.
- `GenerateBlockOption.KeepOnError` keeps the existing blocks when the source does not parse,
  rather than half-replacing a working program with a broken one.

`backupDirectory` is **required**, not optional: generation overwrites blocks of the same name,
and the repository rule is that every write is preceded by an export. The backup deliberately uses
the full XML export rather than the text snapshot, because a snapshot cannot represent LAD and a
backup that silently omits half the program is not a backup.

## Decisions taken

| Decision | Reason |
|---|---|
| MCP in **pure C#**, not TS + sidecar | Openness is .NET; a bridge only adds serialization |
| Base: fork of **heilingbrunner/tiaportal-mcp** (MIT) | 30 tools already done, same target, permissive licence |
| Adopt its `AGENTS.md` + `style.md` + `error-model.md` | Shared logic, option to contribute upstream |
| Downloads only to **PLCSIM Advanced** by default | Safety: a badly generated block on real hardware is an accident |
| SCL over LAD for generated code | The SimaticML XML for LAD is huge and fragile |
| Everything in the repo written in **English** | Upstream is English, Openness is English, mixed-language code is hard to search |

## Analysis of the base: `tiaportal-mcp`

**MIT licence.** .NET Framework 4.8. TIA V20 by default (`--tia-major-version` for others).
Transport is `stdio` only.

### Architecture (2 layers)

```
src/TiaMcpServer/
├── ModelContextProtocol/
│   ├── McpServer.cs      (90 KB) — definition of the 30 tools
│   ├── McpPrompts.cs     (10 KB) — prompts guiding the LLM
│   ├── Responses.cs             — response objects
│   └── Types.cs
└── Siemens/
    ├── Portal.cs         (95 KB) — high-level API over Openness
    ├── Openness.cs              — wrapper around the Openness API
    ├── PortalException.cs / PortalErrorCode.cs
    └── State.cs
```

The separation is clean: the `Siemens/` layer knows nothing about MCP, and the
`ModelContextProtocol/` layer does not touch Openness directly. Keep that boundary.

### The 30 existing tools

- **Connection (3):** `Connect`, `Disconnect`, `GetState`
- **Project (6):** `GetProject`, `OpenProject`, `SaveProject`, `SaveAsProject`, `CloseProject`, `GetProjectTree`
- **Devices (3):** `GetDeviceInfo`, `GetDeviceItemInfo`, `GetDevices`
- **Software (3):** `GetSoftwareInfo`, `CompileSoftware`, `GetSoftwareTree`
- **Blocks (7):** `GetBlockInfo`, `GetBlocks`, `GetBlocksWithHierarchy`, `ExportBlock`, `ImportBlock`, `ExportBlocks`
- **Types/UDT (5):** `GetTypeInfo`, `GetTypes`, `ExportType`, `ImportType`, `ExportTypes`
- **SIMATIC SD documents, V20+ (4):** `ExportAsDocuments`, `ExportBlocksAsDocuments`, `ImportFromDocuments`, `ImportBlocksFromDocuments`

`CompileSoftware` exists → **the closed generate/compile loop is viable from day one.**

### What it does NOT have (verified by grep: 0 matches)

This is our added value. There is no reference at all to:

- `TagTable` → **no tag table management**
- `ExternalSource` / `GenerateBlocksFromSource` → **cannot write SCL directly**
- `Download` → **does not deploy to the PLC**
- `PlcSim` / `Simulation` → **no PLCSIM Advanced integration**
- `Watch` / `ForceTable` → no watch tables

## Roadmap

| Phase | Content | Status |
|---|---|---|
| 0 | Clone and analyse reference repositories | ✅ Done |
| 1 | Build `tiaportal-mcp` and connect to real TIA | ✅ Done |
| 2 | Bulk export → Git (project snapshot to text) | 🔄 `RetrieveProject` done |
| 3 | `WriteScl` through external source + `Compile` with parsed errors | ✅ Done |
| 4 | PLCSIM Advanced integration → automated tests | 🔄 All but the download |
| 5 | "Station" pattern generator from a specification | ⬜ |
| 6 | Documentation, demo, project report | ⬜ |
| 7 | Hardening: the difference between a demo and a tool used all year | ⬜ |
| 8 | Industrial communications: PROFINET, PROFIBUS, OPC UA, MQTT | ⬜ |

## Phase 4 — PLCSIM Advanced, started

The runtime is reachable and `SimulationRuntime` drives it: list, create, start, stop and delete
virtual controllers. `Test10Simulation` 4/4 passing.

Finding the API took some digging. PLCSIM Advanced is installed under
`C:\Program Files (x86)\Siemens\Automation\PLCSIMADV`, but that folder holds only the network
adapter tool. The runtime API is somewhere unexpected:

```
%ProgramW6432%\Siemens\Automation\PLCSIM_V20\resources\bin\wwwroot\assets\lib\runtime\
    Siemens.Simatic.Simulation.Runtime.Api.x64.dll   (v7.0.0.0)
```

`SimulationRuntimeManager.IsRuntimeManagerAvailable` returns true, so the native runtime is
registered and the whole phase is viable.

There is no NuGet resolver for this API as there is for Openness, so the path is a **probe, not a
constant**: `PlcSimApiPath` or the `PLCSIM_API_PATH` environment variable override it, and the
reference is guarded by `Exists()` so a machine without PLCSIM Advanced still builds. The
simulation tools then report the runtime as unavailable rather than failing to compile.

### Two things learned the hard way

- **`Private=false` compiles and then fails at run time.** The API is not on any probing path, so
  it has to be copied next to the output.
- **A `try`/`catch` around the API call does not protect anything.** The CLR loads an assembly
  when it *compiles* the method that mentions its types, not when the line runs, so
  `FileNotFoundException` was thrown before entering the `try` and the graceful degradation this
  class advertises did not exist. The API touch now lives in its own `[MethodImpl(NoInlining)]`
  method, which is what makes the boundary real. `IsAvailable` is asserted in the tests precisely
  because a silently stubbed build would let every other simulation test pass while testing
  nothing.

`CA2000` also caught that `IInstance` is disposable and each handle holds a live connection to a
virtual controller — the same resource rule as TIA Portal objects, and the reason those analyzers
were re-armed.

### Instance lifecycle — done

`Test10Simulation` 7/7. Two facts the failures taught, both now written into the code:

- **`Run()` on a freshly created instance fails with `-52 IsEmpty`.** A new virtual controller is
  powered on but has no program, and an empty PLC cannot enter RUN. Reaching RUN requires a
  download, so RUN belongs with the download tests, not the lifecycle ones. There is a test that
  asserts this failure, so the rule stays documented rather than remembered.
- **`PowerOff()` on an instance that is already off throws `InvalidOperatingState`**, which turned
  every cleanup path into a failure. `DeleteInstance` checks the state first.

Transitions now pass an explicit timeout. The parameterless overloads do not wait for the state
change, so a create-run-stop-delete sequence was racing the controller.

The PLCSIM API throws its own `SimulationRuntimeException`, which was escaping the layer intact —
callers would have faced two unrelated error models depending on which part of the server they
reached. `SimulationRuntime` now has a single decoration point, like `Portal`, mapping to
`PortalErrorCode.SimulationFailed`.

### Download to simulation — written, not yet exercised

The connection configuration had to be discovered rather than assumed:

```
software service: NULL      ← DownloadProvider is NOT a service of PlcSoftware
deviceItem service: ok      ← it belongs to the DeviceItem
MODE: PN/IE
  PC INTERFACE: 'Siemens PLCSIM Virtual Ethernet Adapter'   ← simulation
  PC INTERFACE: 'RZ616 Wi-Fi 6E 160MHz'                     ← real hardware
```

That last pair is the whole safety design. **The PC interface is what decides where a download
goes.** `SimulationDownloader` only ever selects the PLCSIM virtual adapter and refuses when it is
absent, so "simulation only" is enforced by construction instead of by remembering. Downloading to
hardware has no implementation at all — adding one is a decision with a confirmation flow
attached, not a parameter.

A download is interactive: TIA raises prompts and an unanswered one blocks forever. Each prompt
type carries its own selection enum, so there is no generic answer, and a strategy table keyed by
type replaces what would otherwise be a forty-branch switch. **The answers are chosen, not
defaulted** — taking the first enum member would have been wrong, because
`StopModulesSelections` begins with `NoAction` and a download that does not stop the modules
fails. An unrecognised prompt is logged by type name, which is exactly what needs adding.

`DownloadResult` has the same tree shape as `CompilerResult`, so both are reported through
`CompilationReport`: an agent that understands compile errors understands download errors without
learning a second format.

### The download is blocked on a machine setting

`Test11Download` 2/3. The safety check and the not-found case pass; the download itself reaches
TIA Portal and fails with **`Connect to module PLC_0 failed.`**

Two API facts were fixed on the way, both worth keeping:

- **`DownloadOptions.None` is rejected** with "Invalid download option". The call has to say what
  to download, and a virtual controller starts empty, so `Hardware | Software` is the combination
  that makes sense: without the hardware configuration there is nothing for the blocks to run on.
- **The PLCSIM interface is always present**, whether or not an instance exists — it is a driver.
  A test asserting "refuses when no instance is running" was therefore testing a behaviour that
  does not exist. It was replaced by `GetSimulationTargetName`, which reports where a download
  *would* go without performing one. That is a better check of the safety property and a useful
  capability in its own right: an agent should be able to ask where an action would land before
  taking it.

**Status: still failing, and the next step is manual. Do that before writing any more code.**

The last run downloaded to an instance created **outside** the suite, already powered on at the
right address, with the runtime in `TCPIPSingleAdapter` bound to the virtual adapter, and the
software compiling cleanly. It failed identically. That rules out instance creation, addressing
and lifecycle as the cause — everything this project controls is now known-good, and the failure
is in the connection itself.

The environment was also genuinely misconfigured in two ways found along the way, both now fixed
by the user: the virtual adapter had an APIPA address, and PLCSIM had **no interface mapping**,
which surfaced as "interface mapping is invalid or missing" when powering an instance on by hand.
That second one had been visible for hours in `NetInterfaces` and was missed because the probe
read a field name that does not exist on `SNetInterfaceInfo` — PowerShell returns empty for a
missing property, so a broken probe and an empty result look identical. **A diagnostic that cannot
distinguish "asked and got nothing" from "could not ask" will mislead an agent exactly as it
misled this one.** That belongs in the phase 7 diagnostics work.

`Connect to module PLC_0 failed.` survives every change below. Three real defects were found and
fixed on the way — none of them was the cause, and each was announced as though it might be:

1. `DownloadOptions.None` is rejected; the call must say what to download.
2. The download address was not being named, leaving `IsConfigured=false`.
3. In TCP/IP mode a new instance reports **`0.0.0.0`** — it has no address until one is assigned.
   `SetInstanceAddress` fixes that, and the assignment is verified in the test before the
   download runs, so this one is genuinely closed.

The machine's PLCSIM virtual adapter was also on an APIPA address and is now `192.168.0.100/24`,
which needed fixing regardless.

**The method was the problem, not the knowledge.** Six cycles of roughly twenty minutes, each
spent reasoning about the system instead of interrogating it. The one useful step — creating an
instance and asking whether anything answered at `192.168.0.1` — took thirty seconds and produced
the `0.0.0.0` that no hypothesis had considered. The rule earned twice over: **measure the system,
do not reason about it, and check the effect where the failure happens.**

The discriminating test has not been run because it needs the GUI: perform the same download by
hand in TIA Portal against a PLCSIM instance. If that fails too, the environment is not set up and
no amount of code will help. If it succeeds, the difference between what the GUI does and what
`SimulationDownloader` does is the answer, and it will be a short list.

### The GUI answered it: connect through the subnet, not the target interface

Downloading by hand in TIA Portal **works**: `1 compatible devices of 1 accessible devices found`,
CPU at `192.168.0.1`. So the environment is fine and the fault was ours. The dialog also showed
where: **Connection to interface/subnet = `PN/IE_1`**. The code was passing
`TargetInterfaces.First()` — `1 X1` — which the API accepts and then fails on at connection time
with the same useless "Connect to module failed".

`ConfigurationSubnet` is not an `IConfiguration`, but the `ConfigurationAddress` objects under it
are, so the pairing to pass is subnet-plus-address — exactly what the dialog shows: `PN/IE_1` at
the top, `192.168.0.1` in the table below. Fixed, but **not yet verified**: see the hang below.

**When something works in the GUI and not through the API, the GUI is showing the answer.** That
check was proposed three times and skipped three times in favour of another hypothesis, at roughly
twenty minutes each.

### OPEN ISSUE: `DownloadToSimulation` — parked deliberately

**Everything around it is verified. The `Download` call itself is not.** Suite: 79 passing,
3 skipped, 1 failing, and the one failure is this.

Measured, so a future session does not re-derive it:

| Fact | Value |
|---|---|
| Instance reachable | `ping 192.168.0.1` → **True**, `comm=TCPIP`, `IPs=[192.168.0.1]` |
| PLCSIM network mode | `TCPIPSingleAdapter`, bound to the virtual adapter |
| PC adapter | `192.168.0.100/24`, same subnet as the CPU |
| Manual download in the GUI | **works** — `1 compatible devices of 1 accessible devices found` |
| `SUBNET 'PN/IE_1'` | `addresses = [192.168.0.1]` |
| `TARGET '1 X1'` | `addresses = []` |
| `Configuration.IsConfigured` | `False`, before and after every attempt |

Combinations tried against `DownloadProvider.Download`, all failing with the identical and
uninformative `Connect to module PLC_0 failed.`:

1. target interface, `DownloadOptions.None` → rejected: "Invalid download option"
2. target interface, `Hardware | Software`
3. target interface **+ its own address** (there are none, so this degraded to 2)
4. the subnet's address alone as `IConfiguration`
5. target interface as connection **+ the subnet's address** as `ConfigurationAddress`

Not an unanswered prompt: the handler now throws on unknown prompt types and never fired.

**Leads for next time, cheapest first.** `IsConfigured` staying `False` suggests the connection
must be *established* through the composition rather than assembled from leaves — Openness
samples navigate with `Modes.Find(...)`, `PcInterfaces.Find(name, number)`, `TargetInterfaces.
Find(...)`, and that navigation may be what configures it, rather than the objects being passed.
Worth trying before anything else. After that: whether a first hardware download needs the CPU
specified beforehand, and whether TIA's own log records what the working GUI download did
differently.

### Two defects the hang exposed, both fixed

The verification run blocked for **thirteen hours** and had to be killed.

- **An unanswered download prompt blocked forever.** The handler logged unknown prompt types and
  left them at their default, with a comment admitting this "can block the call". It now throws,
  naming the type. A caller with an error can act; a caller with a hang cannot.
- **The suite attached to a TIA Portal opened by hand.** `ConnectPortal` joins a running portal
  rather than starting one, so the run shared the user's session, project and dialogs. The suite
  now refuses to start when any TIA Portal is running, via `Portal.GetRunningPortalCount()`.

A third lesson, from reading the wrong processes while the run hung: CPU climbing on *a* TIA
process was taken as proof that *our* download was progressing. It was the user's manual session.
Same failure as the earlier `SNetInterfaceInfo` probe — **a measurement that does not identify
what it measured is not evidence.**

### Ruled out along the way

**The PLCSIM virtual network adapter had no address on the controller's subnet.**

```
Ethernet 2 (Siemens PLCSIM Virtual Ethernet Adapter) = 169.254.65.88/16   ← APIPA, unconfigured
PLC in project and simulation instance               = 192.168.0.1
Test-NetConnection 192.168.0.1                       = False
```

TIA Portal cannot reach `192.168.0.1` through an adapter sitting on a link-local `169.254.x.x`
address. Everything else was a distraction. The fix is a static address on that adapter, in the
same subnet as the controller and different from it — for example `192.168.0.100/24`. It needs
administrator rights and it changes the machine's network configuration, so it belongs to the
user and to the install documentation.

**How three attempts were wasted, so it does not happen again.** The first dump already contained
`IsConfigured=False`, and the adapter's address was one command away throughout. Instead the mode
was blamed, changed *in a different process*, read back in that same process, and declared
applied — verifying an effect where it could not be observed. The rule this earns: when a change
is supposed to fix something, check it where the failure happens, not where the change was made.
The decisive check cost one command once the guessing stopped.

### Earlier evidence, kept because it rules things out

```
NetworkMode = Softbus
INSTANCE TiaMcpInspect_...: state=Stop cpu=CPU1500_Unspecified
  IPs = [192.168.0.1]
TARGET = Siemens PLCSIM Virtual Ethernet Adapter
PROJECT PLC 'PROFINET-Schnittstelle_1' address = 192.168.0.1
```

The addresses **match**, so the second candidate — an IP mismatch between the virtual controller
and the project — is ruled out. What remains is the mode: the instance is reachable over the
PLCSIM softbus, while the download is aimed at the virtual Ethernet adapter, which only carries
traffic when the runtime is in `TCPIPSingleAdapter` or `TCPIPMultipleAdapter`. No softbus PC
interface is offered by the CPU, so in this mode there is nothing valid to target.

The fix is `SimulationRuntimeManager.NetworkMode = TCPIPSingleAdapter`, applied **once, from
outside the server**, on 2026-08-12.

It is deliberately not exposed as a tool. Flipping a global setting on the developer's machine is
an installation step, not a runtime capability, and handing an agent the ability to reconfigure
PLCSIM is exactly what phase 7 exists to prevent. It belongs in the install documentation, and
`SimulationRuntime.NetworkMode` reports it so a diagnostic can say why a download cannot connect.

`SimulationRuntime.NetworkMode` and `SimulationInstanceInfo.IpAddresses` were added while chasing
this and are worth keeping: the failure TIA reports, "Connect to module PLC_0 failed", says nothing
about the real cause, and these are what turn it into something diagnosable. The test project
deliberately does not reference the PLCSIM API — reaching past our own layer to inspect the
runtime would have been the easy way and the wrong one.

### Next in phase 4

1. Decide the PLCSIM network mode, then finish the end-to-end download.
2. Read and write PLC tags on the running instance, so a test can drive inputs and assert outputs.
3. Expose the simulation tools over MCP.

## Phase 7 — hardening: from a demo to a tool used for years

The goal is not this year's project. It is that a **coding agent** drives this server across every
project of the degree, and keeps being useful years from now. That reframes what "professional"
means here: the primary user is not a person reading a screen, it is a model choosing a tool from
a description and acting on whatever comes back. Everything below follows from that.

### 1. Rails the agent cannot walk off

An agent will eventually call the destructive tool with the wrong path. The server has to be the
thing that makes that survivable, because the agent will not be.

- **A backup registry, not a parameter.** `backupDirectory` is currently something the caller
  passes and can therefore forget, mistype, or reuse. Backups should go to a configured root, be
  timestamped and rotated, and be listable and restorable through `ListBackups` / `RestoreBackup`.
  A backup nobody can find is not a backup.
- **`dryRun` on every write tool**, reporting exactly what would change. This is how an agent
  proposes a change for review instead of performing it.
- **An audit trail** of every write: when, which tool, which blocks, which backup. When something
  breaks three sessions later, this is the only way to know what touched it.
- **A hard gate on downloads to physical hardware.** CLAUDE.md already forbids it without explicit
  confirmation; that rule currently lives only in prose an agent may not have in context. It
  belongs in the code, as a refusal by default and an explicit opt-in argument.
- **Idempotency.** Calling `WriteScl` twice with the same source should be a no-op the second
  time, not a second overwrite.

### 2. Feedback an agent can actually act on

The generate-compile-fix loop is only as good as the errors it feeds back.

- **Map compiler messages to SCL source lines.** Today an error says "network 1 of FC_Block". The
  agent wrote *text*, and needs to know which line of the text it submitted is wrong. Without
  this, fixing is guesswork on anything longer than a toy block.
- **Cross-references**: which blocks call this one, which tags it touches. Openness exposes a
  `CrossReference` API. An agent asked to change a block cannot judge the blast radius without it.
- **Compile only what changed**, so the loop is seconds rather than a minute.

### 3. The gaps a real project will hit

- **Tag table writing.** We can export tag tables but not create or modify them. SCL that
  references tags is useless if the tags cannot be declared, and every real project needs them.
- **`DeleteBlock` and `RenameBlock`.** There is currently no way to remove a block an agent
  generated by mistake — the project only accumulates.
- **A companion XML export for LAD, FBD and GRAPH**, so a snapshot can be complete. Today a
  snapshot silently describes only the text-representable part of a program.
- **Watch and force tables**, which is how anyone actually debugs a running PLC.

### 4. Generality and longevity

This is what makes it last past this project and past V20.

- **No assumptions about the project.** Nothing in the server should know about four stations.
  The station pattern belongs in `spec/`, as data the agent reads, not as code.
- **A reusable pattern library** in `spec/`: SCL snippets, block templates, naming conventions.
  This is what turns "the agent writes SCL" into "the agent writes *our* SCL" on project after
  project.
- **TIA version independence.** V20 is hardcoded as the default today. V21 will arrive during the
  degree; the resolver already supports V17 to V20, so the version belongs in configuration and
  the version-specific behaviour behind a check, not scattered through the code.
- **Prompts that teach the workflow.** `McpPrompts` is inherited and generic. An agent that is
  told "retrieve, snapshot, write, compile, read errors, fix, snapshot again" will use the server
  correctly on the first attempt instead of the fourth.

### 5. Operability

- **A diagnostics tool.** The first session of this project was spent by hand checking group
  membership, `TiaPortalLocation`, .NET version, Openness versions and licences. That check should
  be one tool call, so the first thing an agent does on a new machine is find out what is missing.
- **Structured logging with levels**, all to stderr, since stdio is the transport.
- **Packaging**: a single-file executable and an install document, so this is installable rather
  than buildable. The `vscode-tiaportal-mcp` reference repo shows the extension route if it is
  ever wanted.
- **CI that builds and runs the analyzers** on GitHub Actions. The tests need TIA Portal and
  cannot run there, but a build that enforces the rules on every push still catches most of it.

### 6. Paying off the debt ledger

The `NoWarn` lists in both csproj files are meant to shrink, and one entry already has.

- `CS1591`: 424 public members without XML doc.
- `CA2254` (94) and `CA1062` (56).
- **Split `McpServer.cs` (90 KB) and `Portal.cs` (102 KB)** by functional area. Our own rule caps
  a class at 300 lines, and these are the two files that break it worst.
- Convert the 30 inherited response objects to immutable, so the file stops being half and half.
- **Offer the four upstream fixes as pull requests.** They are real bugs in a public MIT project,
  and contributing them back is also the cheapest way to stop carrying a private fork forever.

## Phase 8 — industrial communications

The degree covers PROFINET, PROFIBUS, OPC UA and MQTT, and the server should carry that weight
too. What follows separates what Openness genuinely supports from what it does not, because
promising the second kind would waste time later.

### What Openness supports well — network topology

This is the strongest ground and the most useful.

- **Read the topology**: devices, their interfaces, IO systems, subnets and addresses. The
  `NetworkInterface` service and its `Nodes` already gave us `192.168.0.1` while debugging the
  download, so the API is right there.
- **Create and connect**: add a device, assign its interface to a subnet, build a PROFINET IO
  system, set device numbers and addresses.
- **Assign IO devices to a controller**, which is the actual work of wiring a PROFINET cell.
- **Export and import the hardware configuration as text**, so the network layout goes into Git
  next to the code. Today `ExportSourceSnapshot` covers only the program: a snapshot that
  describes the software but not the network describes half a project.

A `GetNetworkTopology` tool matters beyond configuration: an agent asked to write code for a
distributed cell cannot address IO it cannot see.

### PROFIBUS — verified, not assumed

"It comes for free" was the guess; this is the check. **Openness models no separate DP master
system** — there is no `DpMasterSystem` type, only mode enums — so a PROFIBUS master system is
created through the very same `IoController.CreateIoSystem` call as PROFINET.

The fixture turned out to carry four `CP 5622` PROFIBUS cards, unconnected, at station address 2,
which made it testable here rather than in theory. `Test13IoSystem` 7/7 includes creating a DP
master system on one of them and confirming the card ends up on a subnet.

Two things the same dump exposed, both worth having:

- The topology reported a bare `type=16` — a net type value the published enum has no name for.
  `ToString()` renders that as a number, which reads like data rather than like a gap; it now
  renders as `Unknown(16)`.
- Several interfaces carry an IP and belong to **no subnet at all** (`PROFINET onboard_1` at
  192.168.0.2, among others). That is precisely the silent misconfiguration the topology tool was
  built to surface, showing up unprompted in a real project.

Still open here: PROFIBUS devices usually arrive as **GSD files**, and whether V20 exposes GSD
installation through Openness has not been checked.

### OPC UA — reading and exporting done

`GetOpcUaInterfaces` and `ExportOpcUaInterface`, over
`PlcSoftware.GetService<OpcUaProvider>()` → `CommunicationGroup.ServerInterfaceGroup.
ServerInterfaces`, where each interface has `Export` and `Import`. `Test14OpcUa` 4/4.

**The obvious candidate is a dead end and cost a detour.** `HW.Utilities.OpcUaExportProvider`
exists, is named exactly right, and has a method taking a `DeviceItem` and a file — and is
unreachable: no public constructor, and nothing in the API returns one. The reachable path is a
different type in a different namespace. Written down here so nobody follows the name again.

A server interface is the contract between the PLC and every client that talks to it. It is
configuration rather than code, which is exactly why it belongs in version control: changing it
breaks every client without touching a line of SCL.

Still to do here: enabling the server and publishing tags is configuration this server does not
write yet, and the verification half — connecting an OPC UA client to a simulated CPU and
asserting a published tag is readable — needs the download, so it is behind that open issue.

### MQTT

Different in kind, and worth being clear about: **an S7-1500 has no built-in MQTT server**. MQTT
means the PLC acts as a client, through a library such as LMQTT or a hand-written FB over the
open user communication blocks (`TCON`, `TSEND`, `TRCV`).

So MQTT is not a configuration feature here, it is **generated code** — which is precisely what
this server is already good at. The realistic shape is a `spec/` pattern for an MQTT client FB
that phase 3's `WriteScl` instantiates, plus a test that runs it on PLCSIM against a local broker
and asserts a message actually arrives. Claiming "MQTT support" as a checkbox would be dishonest;
generating and *verifying* an MQTT client is real.

### `GetNetworkTopology` — done

Reads every device interface in the project with its address and subnet, walking the device tree
recursively because devices nest: a rack holds a CPU which holds the interfaces. `Test12Topology`
3/3 passing; it finds `PLC_0` at `192.168.0.1` on `PN/IE_1`.

An interface attached to no subnet is **reported, not skipped**. An unwired interface is a common
and otherwise silent reason a download or an IO connection fails, and the tool's message counts
them explicitly.

This is also the answer to a question that cost real time during the download work: the CPU's
address had to be dug out by hand with a throwaway probe. Nobody should have to do that again.

Chosen as the next step after measuring that **PLCSIM tag access is by name and needs
`UpdateTagList()`, which reads the tag list from a downloaded program** — so reading and writing
tags is blocked by the same open issue, and is not the independent path it looked like.

### The network is in the snapshot

`ExportSourceSnapshot` now also writes `network/topology.txt`, so a snapshot describes the network
as well as the program. The same blocks addressing a device at a different address are a different
system, and nothing in the previous export would have shown it.

**Openness V20 exposes no hardware export** — no AML, no `Device.Export`, only
`ExportProjectTexts` — so the file is reconstructed from what can be read. It does not capture
module part numbers or rack layout; it captures what changes between revisions: which device sits
on which subnet, at which address.

Rows are sorted, and a test exports twice and compares. Line order that followed whatever order
TIA happened to enumerate devices in would produce phantom diffs, and phantom diffs train
everyone to ignore real ones.

Also found while looking: **`Siemens.Engineering.HW.Utilities.OpcUaExportProvider` exists**, which
is the entry point for the OPC UA work later in this phase.

### Order for the rest

1. ~~`GetNetworkTopology`~~ — done.
2. ~~Hardware configuration in the snapshot~~ — done, within the limits of the API.
3. ~~PROFINET IO system creation and device assignment~~ — done. `Test13IoSystem` 6/6.

   `NetworkConfigurator` creates an IO system on a CPU and attaches devices to it, over
   `IoController.CreateIoSystem`, `IoConnector.ConnectToIoSystem` and `Node.ConnectToSubnet`.
   The objects live in different places — a controller exposes an `IoController` on its
   interface, an IO device exposes an `IoConnector` on its own — and neither is reachable from
   the device itself, because a CPU's PROFINET interface is a *child* device item. Same nesting
   the topology reader walks.

   Two decisions worth keeping:

   - **An interface already on a subnet keeps it.** Rewiring a working network because a name
     did not match would be a destructive surprise.
   - **The backup is mandatory**, as with `WriteScl`. Rewiring a network without recording what
     it was is not undoable by reading the result.

   A test asserts that attaching the CPU to its own IO system is refused. That failure was found
   by writing the test wrong — a CPU is the controller, not one of its devices — and the code was
   right, so the test now documents the rule instead of the mistake.

   PROFIBUS uses the same three concepts, so this should carry over with little more than a
   different subnet type.
2. Hardware configuration in the snapshot, so the network is versioned with the code.
3. ~~PROFINET IO system creation and device assignment~~ — done.
4. ~~PROFIBUS~~ — done and verified: the same `IoController.CreateIoSystem` call, because
   Openness models no separate DP master system. GSD installation support is still unchecked.
5. OPC UA: listing and exporting server interfaces is **done**. Still to do: enabling the
   server and publishing tags, and verifying against a simulated CPU — the latter needs the
   download, so it sits behind that open issue.
6. MQTT as a generated, tested pattern in `spec/`. Not started, and it is code rather than
   configuration: an S7-1500 has no MQTT server, so the PLC is a client written in SCL.

## Available assets

- **`repos/tiaportal-mcp/tests/TiaMcpServer.Test/assets/TestProject1.zap20`** (3.6 MB) — a real
  TIA V20 project, usable as an immediate test bench. Solves the lack of a project of our own.
- Siemens SCE documents (free, in Spanish) — additional teaching projects.

## Design: the "station" pattern

A standard interface to instantiate four times. It is the core of the final project.

```
FB_Station
  IN : Start, Reset, Enable, ModeAuto, ModeManual
  OUT: Busy, Done, Error, ErrorId, Ready
  IN_OUT: PieceId          // traceability between stations
  STATIC: Step (internal sequence, GRAFCET)
```

An `FB_Coordinator` manages the handshake between the four instances: who holds the piece,
when it is released, and what station N does if station N+1 is in a fault state.
