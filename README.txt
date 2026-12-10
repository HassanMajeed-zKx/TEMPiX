ResNet Connect 1.0.0 — compact Windows x64 release

RUN AND REQUIREMENTS
Run TEMPiX.exe and accept Windows administrator elevation. Only this EXE
is needed. The hostel configuration, scripts, icons, notices and application
libraries are embedded. No external JSON, DLLs or EXE.config are required.
Uses Windows' built-in .NET Framework 4.8/WPF: included with Windows 10 version
1903 and later, and Windows 11. No separate .NET 10 Desktop Runtime installation
or runtime download is needed. This is a single-file Windows application using
the OS-provided Framework, rather than a bundled modern .NET runtime.
Requires x64 Windows, built-in PowerShell/CIM/Task Scheduler and suitable Ethernet.
Use a direct cable from the hostel outlet to the laptop. Accept the disclaimer.

SIZE
The old 61.6 MB build bundled .NET 10 and WPF runtime binaries. The compact build
uses the Windows-provided runtime and embeds only its managed compatibility
libraries. The project and build.ps1 both reject releases over 10,000,000 bytes.
Build output prints the exact final size. All release aliases now produce the
same compact EXE; no larger standalone release or runtime-dependent .NET 10
edition is delivered by build.ps1.

CONNECTION AND RESTORATION
The optimized ARP discovery, five-address conflict batch, revalidated cache,
Windows duplicate-address detection, bound gateway/DNS/HTTPS verification and
original sequential fallback are retained. Every original candidate, host range
and subnet mask is preserved. Never configure multiple candidate IPs concurrently.
After verification, the interactive Windows shell opens YouTube once in the
user's default browser. If an unelevated shell is unavailable, the connection
stays active and the app explains how to open the page. Offline static sessions
are clearly labeled. Disconnect restores DHCP and automatic DNS on the selected
Ethernet adapter. For a matching ResNet assignment, it checks IPv4 and DNS
directly and runs the Windows reset commands without starting PowerShell.
An interrupted or unfamiliar state is handled by the existing recovery check.
Minimize hides to the tray without changing the session or six-hour timer.
X, Alt+F4 and tray Exit cancel work, reset the adapter and terminate. A reset
failure keeps the recovery record and offers retry. Verification checks automatic
settings independently of lease acquisition or internet access.
The startup disclaimer explains that a connection replaces custom IPv4 and DNS
settings on the selected adapter. Previous custom settings must be reentered if
needed. The connection does not require a reproducible route table, a working
original gateway, or a successful ARP discovery response.
Link or address loss triggers a guarded disconnect. Replugging enables a new
connection. IPv4 or DNS settings detected as external changes are preserved.

DIAGNOSE
RUN DIAGNOSTICS and REFRESH execute basic ipconfig, with no /all switch. Output
retains formatting, scrolls, stays in memory and can be copied to the clipboard.
Last refresh and errors remain visible. No settings are changed or reports saved.
Developer connection timing summaries remain in memory in the diagnostic view.

SPEED TEST
Only download Mbps is measured or displayed. Three adaptive HTTPS GET samples to
speed.cloudflare.com/__down use bounded payloads and timeouts. No upload test,
latency probes or jitter calculation remain. Only complete verified payloads count
as throughput: decimal megabits divided by completed request seconds, including
request overhead. Failed/partial measurements remain clearly identified.
The active/selected Ethernet source and interface are bound for DNS and HTTPS.
When no ready Ethernet address exists, the UI labels the Windows default route.
HTTPS certificate/hostname/chain validation is retained. The Framework transport
uses bound sockets and SslStream, without a driver, browser test or new service.
Cancel, Disconnect, expiry and Exit stop speed traffic without waiting for its task.
This is an independent client; no Cloudflare endorsement or affiliation is claimed.

PRIVACY AND RECOVERY
Diagnostics and speed results remain in memory. No reports, history or copied
output are written to Desktop, Downloads or Documents. Last-success hints,
pending recovery records and the recovery helper use the protected directory
PROGRAMDATA\ResNetConnect\Recovery with administrator/SYSTEM permissions.
An existing LOCALAPPDATA\ResNetConnect hint can be read on upgrade. New hints
are written to protected storage to keep elevated file writes out of paths
that standard users can redirect. Candidate data and ARP are always revalidated.
Installing/replacing ResNetConnectRecovery's SYSTEM task requires explicit setup
approval; existing approved tasks are verified. After an app crash the
independent watchdog resets the adapter. After a Windows crash the recovery
task can run once Windows starts. Recovery retries temporary Windows failures
and keeps the pending record until it verifies automatic IPv4 and DNS.
An older pending record can be retired after automatic settings are verified.
If the older adapter still has manual settings, the app asks before resetting
it. Declining keeps the record and leaves the adapter alone. No service/driver is added.
OS crashes/power loss prevent code running until Windows restarts. Physical reboot
and power-loss recovery have not been tested. No unconditional crash guarantee
can be made. Third parties process ordinary network request metadata.

BUILD
Install .NET 10 SDK x64 on the development machine, then run:
  powershell -File .\build.ps1
This restores the official Framework reference assemblies and managed compatibility
packages from NuGet. End users do not need the SDK. Produces TEMPiX.exe with
identical artifacts\standalone and artifacts\small copies for old path compatibility.
Legacy -Release Standalone/Both/Small arguments are accepted; all build one format.
Only a verified under-limit administrator EXE is copied into the final locations.
The source hostels.json remains the sole configuration source; rebuilding embeds it.

VERIFICATION
Run powershell -File .\verify.ps1 from the source folder for the regression
suite. Add -LiveReadOnly to compare native and CIM discovery, run selected-Ethernet
ARP and HTTPS checks, measure Cloudflare download, and verify the desktop shell.
The script builds an isolated development EXE with an asInvoker manifest and
uses simulated adapter writes. Ship the EXE from build.ps1 instead.

Developer modes (built by verify.ps1 with VerificationBuild=true):
--verify, --verify-engine, --verify-optimization,
--verify-restoration, --verify-recovery, --verify-lifecycle, --verify-close-processes,
--verify-speed, --verify-https, --verify-release. Normal release execution requests
administrator elevation. For non-elevated development checks, build with an explicit
asInvoker test manifest into an internal test directory; never distribute that build.
--verify-speed-live and --verify-https-live send real interface-bound traffic without
adapter writes. --verify-adapter-readonly and --verify-gateways inspect/probe only.
Scripts\VerifyAdapterScript.ps1 tests actual script functions with mocked boundaries.
--verify-published <EXE> runs the release's embedded --verify-release checks and
returns their exit code. --benchmark-live and --benchmark-restoration modify the adapter and require
network-owner authorization. No real adapter writes were performed for this update.
Simulated adapter tests do not establish real university connection/restoration speed.

LIMITATIONS
Draft Terms require Pakistani legal review; owner, university and support details
remain unfilled. No university endorsement is represented. Compatibility with every
Windows/device combination, a pristine Windows VM and physical crash/reboot recovery
has not been tested. Build-size enforcement uses the stricter decimal 10 MB limit.
Windows' installed Framework is an OS prerequisite, not an embedded runtime.
See AUDIT.md for findings, benchmark methodology and the remaining hardware tests.
See AUTOMATIC-RESET.md for the current adapter and recovery behavior. The earlier
GATEWAY-FIX.md describes the superseded static restoration approach.

References
Windows Framework inclusion: https://learn.microsoft.com/dotnet/framework/install/on-windows-and-server
Cloudflare endpoint reference: https://github.com/cloudflare/speedtest

Original supplied hostels.json SHA256:
34503E65FAA04DEDC39AD9917445E13C103DF9424314ED0F982FA3FB971E2690
