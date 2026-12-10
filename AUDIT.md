# ResNet Connect engineering audit

9 December 2026 · Windows x64

This report records the engineering audit build. See [the gateway fix](GATEWAY-FIX.md) for the follow-up release and its checksum.

The final executable is **1,948,160 bytes** (1.95 MB decimal). It uses Windows’ installed .NET Framework 4.8. A single-file release check loaded the exact published binary from a folder containing only the EXE, verified the embedded managed libraries and loaded the WPF resources. A separate non-elevated build exercised the application and its helper processes. The published EXE contains the `requireAdministrator` manifest and is unsigned.

The supplied `hostels.json` is unchanged. The embedded copy contains all 12 hostels and 84 candidate entries in their original order. The /23 mask, authorized range and configured DNS values are preserved. ARP replies help prioritize a candidate. They cannot establish a switch VLAN or reserve an address. Windows duplicate-address detection remains required, and the sequential fallback still evaluates individual candidates.

## Findings and changes

| Severity | Finding | Change and verification |
| --- | --- | --- |
| High | Normal restoration could overwrite settings changed outside the app. The startup watchdog separately checked ownership and restored under two adapter lock acquisitions. | Added ownership checks to the normal write and restoration paths. Crash recovery now holds the adapter mutex across read, ownership check, restore and verification. A changed-state fixture proves the normal path refuses an external change before writing. |
| High | A crash between the first static DNS write and additional DNS writes could leave a list that recovery rejected. | The managed and PowerShell policies recognize the ordered prefix that these writes can leave. Tests reject a non-prefix and run the actual recovery script against a partial DNS fixture. Route ownership uses the native route metric offset, excluding the interface metric. |
| High | Cancellation enumerated and killed a process tree by PID. A child could start after enumeration or outlive a killed application. | PowerShell and other bounded helpers use Windows Job Objects. A mutation request stays on the app side until the helper is assigned. Cancellation, timeout and app exit terminate job members. Deadline tests exercise real helper processes. |
| High | The elevated app replaced files through a predictable path in a user-writable cache directory. Recovery startup also adopted pre-existing directories by rewriting permissions. | New hints use the existing protected recovery directory and unique atomic staging files. Existing LocalAppData hints can be read on upgrade. Recovery rejects unexpected owners, ACLs and links before loading or replacing protected files. Elevated helpers specify the Windows system directory and inbox PowerShell module path. |
| Medium | The default browser was invoked from the elevated app. | The app delegates to the interactive desktop shell after checking its elevation. It reports a browser handoff failure without undoing a verified connection. COM lookup was exercised on the real desktop. Browser-launch sequencing and failure were simulated. [Microsoft guidance](https://devblogs.microsoft.com/oldnewthing/20131118-00/?p=2643) |
| Medium | DNS accepted replies based on transaction ID and could use an unrelated answer record. Speed test implemented its own resolver flow. | Both features use one interface-bound resolver. It checks question name, class and type, follows the returned CNAME chain and disregards unrelated A records. TLS hostname and certificate validation remain in place. Bounded HTTPS rejects ambiguous framing and truncated samples. [DNS message format](https://www.rfc-editor.org/rfc/rfc1035.html) |
| Medium | Initial physical Ethernet discovery launched PowerShell. Loss of a connected adapter could leave the UI showing Connected, and Windows logoff was vetoed even while disconnected. | Normal discovery uses IP Helper and can fall back to CIM. The mutation script still checks physical identity. Link or assigned-address loss starts guarded restoration, and replugging enables manual reconnect. Windows shutdown is deferred by the app only during network work. [Windows interface structure](https://learn.microsoft.com/en-us/windows/win32/api/netioapi/ns-netioapi-mib_if_row2) |
| Medium | UI code could cancel a connection before joining its rollback. This could repeat a failed rollback in the same action. | The UI now enters the shared Disconnect path first. Closing during an in-flight restore joins it. The UI displays restoration in progress and only reports a completed disconnect after verification. |
| Low | The watchdog parsed its journal ten times per second while idle. Repeated helpers reloaded the same adapter script, and several obsolete helper paths remained. | The watchdog waits on the owner process handle and checks journal existence once per second. It detects owner exit through the process handle. Removed the unused managed watchdog modes, PID-tree walker, legacy `SendARP` helper, duplicate DNS flow and redundant reference-assembly metapackage. Cached embedded script text and added transitive NuGet auditing to builds. |
| Low | Tray status could imply an online connection during a static-only session. Large window minimums squeezed the interface at high DPI. | Updated tray and connection labels, kept the taskbar fallback when tray initialization fails, and enabled per-monitor DPI awareness. Reduced the minimum window to 720 × 540 device-independent units. Automated layout checks use the declared minimum size. [WPF support in .NET Framework 4.8](https://learn.microsoft.com/dotnet/framework/whats-new/) |

## Before and after measurements

Measured with `Stopwatch` on Windows 11 Home x64, build 26300. The network profile used the current Ethernet lease and existing routes. The two builds ran sequentially against live, variable network conditions. Stages overlap, so their times cannot be added. Startup and memory used three separate launches of the simulated preview in each build, timed to the first main window handle. The preview excludes UAC, disclaimer interaction and production recovery startup. Its idle CPU sample was approximately five seconds per run.

| Measurement | Before | After |
| --- | ---: | ---: |
| Published EXE | 1,935,872 B | 1,948,160 B |
| First preview window, median of three runs | 822 ms | 809 ms |
| Preview working set, median | 123.00 MiB | 123.82 MiB |
| Preview private memory, median | 107.85 MiB | 108.40 MiB |
| Preview idle CPU, five-second samples | 0 ms observed | 0 ms observed |
| Read-only Ethernet discovery | 2,246.44 ms | 30.07 ms |
| Configuration load, cold, including first parser use | Uninstrumented | 427.20 ms |
| Original DHCP snapshot read | 22.52 ms | 21.32 ms |
| Gateway discovery | 581.34 ms | 525.61 ms |
| Conflict probe batch | 566.12 ms | 525.69 ms |
| Readiness of existing address | 17.43 ms | 18.80 ms |
| Gateway verification | 230.66 ms | 204.09 ms |
| DNS resolution | 91.71 ms | 75.95 ms |
| HTTPS verification | 595.81 ms | 573.08 ms |
| Independent configuration readback | 22.55 ms | 22.60 ms |
| Full read-only profile | 4,600.17 ms | 2,262.07 ms |
| Disconnected close request to WPF `Closed` | 46.79 ms | 42.50 ms |
| Connected close request to `Closed`, simulated adapter | 43.00 ms | 42.81 ms |

The baseline wall time already included configuration loading. The major measured difference is adapter discovery. ARP wait windows, helper startup and HTTPS response time now dominate the read-only profile. The final engine fixture took 121.16 ms on the sequential path with three simulated writes, 32.81 ms on fresh optimized discovery with one simulated write and 8.77 ms with the validated cache and one simulated write. Those runs exclude Windows adapter and network latency. IP assignment, post-assignment DAD, real Connect and real Disconnect timing require a controlled adapter write test. The 1–3 second cached Connect, 2–5 second fresh Connect and sub-second Disconnect remain targets.

## Verification results

The release build completed with zero warnings and errors. NuGet’s direct and transitive advisory check reported zero known vulnerable packages from the configured source at the time of the audit. `verify.ps1 -LiveReadOnly` passed **213 core assertions** plus the live checks. The live HTTPS run repeats seven local framing checks, yielding 230 printed pass lines across the whole run. The Cloudflare test completed at **63.42 Mbps** over the selected Ethernet interface.

| Core suite | Assertions | Coverage |
| --- | ---: | --- |
| Configuration and startup controls | 19 | Original JSON, candidate ordering, invalid input and disclaimer |
| Connection engine | 59 | Conflict handling, fallback, verification, browser sequencing, deadlines and rollback |
| Optimization and cache | 12 | Candidate selection, stale hints, overlapping /23s and configuration-only DHCP verification |
| Restoration concurrency | 7 | Join, cancellation, failure and retry |
| Recovery | 17 | Journal round trip, partial DNS, external settings, startup script and watchdog |
| Speed and HTTPS | 13 | Download-only samples, failures, cancellation and malformed or non-TLS responses |
| WPF lifecycle | 51 | Link loss and replug fixtures, tab changes, clipboard, timer, tray, contention, exit and activation |
| Separate-process exit | 12 | Complete termination from disconnected, connected, connecting, Alt+F4, tray and speed-test states |
| Single-file release | 4 | Embedded config, scripts, dependencies, UI and size |
| PowerShell adapter script | 19 | Mocked Windows calls, write scoping, DHCP, static state, refusal and verification |

Real checks included one physical Ethernet adapter, native/CIM identity comparison, ARP on the selected interface, bound DNS and TLS, basic `ipconfig`, clipboard, the Windows tray and cross-process activation. A real child process was forcibly terminated in the recovery fixture. Its actual watchdog verified simulated restoration in 354 ms. All IPv4/DNS changes in this audit were simulated. No production recovery task was registered during testing.

## Remaining release validation

- **Authorized hostel or isolated switch test:** measure fresh and cached Connect, actual static assignment and DAD, DHCP and static Disconnect, concurrent clients competing for addresses, real default-browser opening, and fallback on misleading DHCP, proxy ARP or partial connectivity. The local read-only run cannot establish these behaviors on the university network.
- **Adapter and OS matrix:** exercise USB and multiple Ethernet devices, Wi-Fi and VPN alongside Ethernet, cable removal during actual writes, Windows 10, high-DPI monitor transitions and real Windows tray restarts. The current hardware run covered a single Ethernet adapter on Windows 11.
- **Crash and power matrix:** exercise installed-task permissions and startup ordering, live termination during a write, OS shutdown, sleep, hibernation and power loss. The journal and independent watchdog are designed to recover after Windows can run them. If a device is absent or ownership is ambiguous, the journal is retained. Windows provides no atomic compare-and-write across other administrators or software. An already issued OS write can still be finishing when the app must recover.
- **Public distribution:** the EXE is unsigned. The Terms remain draft pending legal review and publisher/support details. Compatibility was verified with the installed Windows Framework, with no clean-VM or hardware certification claim.

## Reproduce and identify the release

Run `powershell -File .\build.ps1` from the source directory with the .NET 10 SDK. Run `powershell -File .\verify.ps1` for the regression suite and add `-LiveReadOnly` for the read-only Ethernet profile and speed test. The development test EXE stays under `.buildhome`. A clean extraction of the source archive built successfully. The build copies the administrator release only after verifying the manifest and enforcing the 10,000,000-byte cap. A 10,000,001-byte fixture confirmed the cap rejects oversized output.

- Executable SHA-256 `3DE3C47506F838F755F43138F2C09983CDEC6C0E988010A53244ECD0F5466C77`
- Original and final `hostels.json` SHA-256 `34503E65FAA04DEDC39AD9917445E13C103DF9424314ED0F982FA3FB971E2690`
