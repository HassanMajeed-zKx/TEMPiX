# Automatic IPv4 and DNS reset

The subsequent fast-disconnect update preserves this reset policy. See README.txt for the current release behavior.

The baseline Windows x64 build was **1,940,480 bytes**. It embedded all 84 supplied hostel candidates and used the .NET Framework 4.8 already available on compatible Windows versions. Its EXE SHA-256 was `4A2C570C07D71D2B51073560F520B9820FA81A5911FAF6ACC0E767A2C80EACAC`.

## What changed

The last release required `Read-StaticStore` to enumerate active and saved routes and reconstruct the original static configuration. Its capture check rejected a default route if its protocol was not `NetMgmt`, if it was marked published, or if its lifetimes differed from infinity. The older WMI metric and gateway-count checks served the same restoration requirement. The current Connect path uses neither check. It reads the adapter identity, IPv4 mode, manual address entries and DNS mode to recognize changes outside the session. It never inspects or validates the original default route, route protocol, origin, publish state, lifetime or saved routes before assignment.

The startup agreement explains that the app replaces the selected Ethernet adapter’s manual IPv4 and DNS settings. The app journals the intended trial before writing. The Windows backend changes IP, subnet mask and default gateway with `netsh interface ipv4 set address`, and sets the supplied DNS list with the IPv4 DNS commands. It issues no route deletion command. Windows manages the default gateway associated with the selected interface. ARP responses still guide the optimized path, and zero replies allow the sequential path to attempt a candidate. [Microsoft’s netsh interface documentation](https://learn.microsoft.com/windows-server/administration/windows-commands/netsh-interface)

Disconnect, application close, expiry and recovery after an attempted configuration write use DHCP and automatic DNS as their target. Verification checks address mode, absence of manual IPv4 addresses and automatic DNS. It does not wait for a lease or internet service. The app reports the failed netsh command, its process exit code and command output when Windows returns a failure. It separately reports a mode or address mismatch if a command succeeds but readback differs.

The startup watchdog and app both retain a pending journal when reset fails or an unrelated change prevents safe recovery. Earlier records never trigger an unattended reset of manual settings. The app can retire one after it verifies automatic IPv4 and DNS or, if manual settings remain, asks for consent to reset the specific recorded adapter. Approval is tied to that record. Declining leaves the record and settings in place.

## Verification

- Before integration, tested the assignment and reset functions against a simulated Windows boundary. The fixture checked IP, subnet mask, gateway, DNS list, DHCP, and automatic DNS individually. The Windows installation’s command help and Microsoft documentation confirmed the command forms available to the backend.
- The automated adapter fixture started with a wrong static IP, an off-link gateway and a published, finite-lifetime saved route. It verified that normal preflight, assignment and reset never attempted a route-store read. It also checked partial DNS writes, outside configuration changes, unapproved legacy recovery and an unrelated adapter GUID.
- **290 core checks passed.** Engine and separate-process shutdown checks covered the 12 original-configuration fixtures, failed writes, cancellation, and connection with no ARP replies. The clean release check loaded the actual published EXE from an isolated folder and verified its new embedded DHCP-reset implementation. The embedded `hostels.json` has SHA-256 `34503E65FAA04DEDC39AD9917445E13C103DF9424314ED0F982FA3FB971E2690`.
- Live read-only tests confirmed physical adapter discovery, selected-interface ARP, DNS and TLS. The read-only profile took **8.05 seconds** in this run. Configuration reads now use the same Windows helper as the reset guard. The only connected physical Ethernet interface was the computer’s live connection, and the development session was not elevated. No isolated Windows test adapter was available. Actual static assignment, live DHCP reset and the full physical acceptance scenario remain unverified in this environment.

The code changes are in `Scripts/AutomaticAdapter.ps1`, `Scripts/Adapter.ps1`, `Scripts/Recover.ps1`, `Scripts/RecoveryPolicy.ps1`, the Windows backend, recovery and connection services, and the startup agreement. `Scripts/VerifyAutomaticAdapter.ps1` and `Scripts/VerifyAdapterScript.ps1` exercise the Windows boundary without configuration writes. The earlier native restoration implementation was removed.
