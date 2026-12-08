ResNet Connect — ARP-first connection and recovery update

RUN AND UPDATE
Use Exit in the older running app (X only hides it), then launch the updated
ResNetConnect.exe. Windows requires administrator elevation at launch.
Requires Windows 10/11 x64, .NET 10 Desktop Runtime x64, and the supplied
original hostels.json alongside the EXE. The JSON has not been edited/copied.
Published EXE measured 429,765 bytes; it is framework-dependent, not a
runtime-inclusive standalone binary. Build with powershell -File .\build.ps1.

ARP-FIRST CONNECTION
The selected physical Ethernet adapter is revalidated and snapshotted first.
Native IP Helper ResolveIpNetEntry2 sends ARP via the chosen interface index
and its current source address. A single bounded helper probes gateways in
parallel (up to 16 workers), retaining early replies when other probes time
out. No switch ports, VLAN tags, Wi-Fi or VPN configurations are changed.
Windows' built-in API needs no Npcap installation or third-party packet driver.

Responding candidates are tried first, preserving their JSON-relative order.
For each candidate the engine checks likely conflicts, tries a configured
.100-.200 address using that candidate's third octet, applies the fixed
255.255.254.0 mask, its own gateway and configured DNS, checks Windows DAD and
actual configuration, then verifies gateway/DNS/HTTPS connectivity. YouTube
opens only after internet verification; ARP alone never proves internet access
or the switch's VLAN number.

If prioritized attempts fail (or probing has no suitable source address,
receives no replies, or is unavailable), the original algorithm runs over the
full candidate list in original order. Candidates sharing a /23 remain
independent. Three IP attempts remain available for address conflicts; an
unresponsive gateway advances to the next candidate. The previous offline
static-IP retention behavior remains in the fallback, clearly labeled as
unverified internet. Reconnect cache does not replace JSON or skip candidates.

FAST DISCONNECT
Restoration and its independent readback now share one Windows helper process,
removing a second PowerShell startup. WMI method objects are reused within a
transaction. DHCP mode restoration removes this interface's manual IPv4
addresses and enables DHCP using Set-NetIPInterface; it does not explicitly
wait for a DHCP lease or internet connectivity. Static restoration preserves
original addresses, masks, gateway metrics and DNS. Neither path performs
ARP, HTTPS, speed tests or a DAD sleep as a prerequisite for disconnect.
Windows must still finish configuration writes and verification. An in-flight
write is allowed to finish before rollback. Instantaneous disconnect is not
guaranteed; real disconnect latency was not measured on an altered adapter.

CRASH RECOVERY
Before the first network write, the elevated application:
- Creates administrator/SYSTEM-owned internal storage under
  %ProgramData%\ResNetConnect\Recovery with protected ACLs.
- Installs/verifies the ResNetConnectRecovery SYSTEM task, triggered at startup
  and every minute, with retries and no dependency on the user's login.
- Stores and flushes original settings plus intended trial values before each
  write; atomic replacement uses write-through. No session history is kept.
- Starts an independent PowerShell watchdog and waits for its READY handshake.
If any protection step fails, the static-IP write is blocked.

The watchdog monitors PID AND process start time, so PID reuse cannot keep a
lost session alive. After the owning process exits or crashes, recovery reads
the actual adapter state and restores only configurations attributable to the
recorded session (including partial writes). External unrelated changes are
not blindly overwritten. Failed recovery keeps the original snapshot for a
later retry/manual restoration. Success requires independent readback before
the pending snapshot is deleted. A new application launch handles pending
recovery before allowing any connection testing.

ProgramData is used instead of user-writable LocalAppData because SYSTEM must
not execute privileged recovery code from a user-writable folder. Recovery
uses Windows' own powershell.exe and protected generated script, rather than
running a copied application EXE as SYSTEM. Script/journal owners and ACLs
exclude standard-user writes. Execution-policy settings are not changed.
The SYSTEM task is restricted to SYSTEM and Administrators. It remains
installed for recovery; with no pending snapshot it exits without changes.

"App not open" means the owning process has ended. An app minimized to the
tray is still running and intentionally retains its session. Normal Exit,
Disconnect and expiry share the existing serialized restoration mechanism.
An unsafe Exit retains the recovery journal and warns that recovery may fail.

IMPORTANT GUARANTEE LIMIT
No software can execute restoration while Windows is crashed or the device is
powered off. Persistent static settings may exist until Windows starts and
recovery can run. Recovery depends on functioning Windows services/drivers,
storage, Task Scheduler and the adapter being present. If recovery cannot be
verified, the snapshot is retained and new connection writes are blocked.
This is best-effort crash/reboot recovery, NOT an unconditional guarantee that
static settings can never remain after a crash. A real power-loss/boot test
and real adapter restoration after a crash have not been performed here.

VERIFICATION ACTUALLY PERFORMED
- Release build: zero warnings/errors.
- Real selected-interface ARP: eight configured candidate gateways probed,
  one reply including the current gateway, about 2.4-2.5 seconds. Fresh
  before/after Windows reads confirmed no IPv4/DNS changes. No switch VLAN
  was identified by this test.
- Engine simulations: ARP prioritization, failed-priority original-order
  fallback, offline fallback, browser gating, conflicts, cancellation,
  partial-write rollback, DHCP/static restoration, expiry and verification
  failures. Existing diagnostics/tray/single-instance regressions passed.
- Recovery persistence and policy tests passed, including partial settings,
  unrelated external edits, failed verification, retry and PID reuse.
- The actual recovery/watchdog script ran with simulated adapter operations.
  Killing a real synthetic owner process caused simulated restoration in
  about 0.2 seconds. This is NOT a real adapter-restoration speed measurement.
- The actual startup script restored simulated DHCP/static states and retained
  its snapshot after failure. No Windows reboot/power loss was performed.
- Mocked Windows script tests passed for combined restore/readback, DHCP mode
  restoration, exact static restoration and rejection of mismatched readback.
- Privileged storage/SYSTEM-task installation was NOT exercised in this
  non-administrator verification session. --verify-protection reported NOT RUN
  rather than claiming success. First real connection verifies installation
  and watchdog readiness before any adapter write.

DEVELOPER CHECKS (pass/fail output only; no diagnostic contents saved)
Run from this project folder:
  ResNetConnect.exe --verify-engine
  ResNetConnect.exe --verify-lifecycle
  ResNetConnect.exe --verify-recovery
  ResNetConnect.exe --verify-gateways
  ResNetConnect.exe --verify-adapter-readonly
  ResNetConnect.exe --verify
  powershell -File .\Scripts\VerifyAdapterScript.ps1
With administrator elevation, --verify-protection installs/checks protected
storage, the real SYSTEM task and watchdog, reads configuration before/after,
then disarms the test snapshot. It never applies an IP, but the recovery task
remains installed. The other verification modes use simulated writes or
read-only Windows operations. They do not prove a real crash/boot restoration.

No reports, logs, diagnostic files, configuration copies or browsing history
are written in normal operation. Only the protected pending recovery record
exists while restoration is outstanding. SPEED TEST remains a later step.
Original hostels.json SHA256:
34503E65FAA04DEDC39AD9917445E13C103DF9424314ED0F982FA3FB971E2690
