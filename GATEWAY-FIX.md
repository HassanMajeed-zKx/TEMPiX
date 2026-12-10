# Incorrect original Ethernet configuration prevented Connect

Historical release. See [Automatic reset](AUTOMATIC-RESET.md) for the current implementation, which removes the requirement to reconstruct the previous static configuration.

The updated Windows x64 release is **1,970,688 bytes**. It embeds the original `hostels.json`, including all 84 candidates, and uses the same Windows-provided Framework runtime. The release SHA-256 is `5194FAE9BA6EFB26C0480D9BAA8D8E33AD674E5F34E214A4F19932569FC620F7`.

## Root cause

`Scripts/Adapter.ps1` captured `DefaultIPGateway` and `GatewayCostMetric` from `Win32_NetworkAdapterConfiguration`. It projected each metric into an integer, so a missing entry could become zero. The app then refused a static snapshot if any metric was below 1 or above 9999, or if there were more than five gateways. Those checks protected the legacy `SetGateways` path. The app imposed them at capture time, before ARP discovery or a candidate write. The error provides no evidence of a reachability problem and alone cannot tell which comparison triggered on the reported adapter. [Microsoft’s SetGateways documentation](https://learn.microsoft.com/windows/win32/cimwin32prov/setgateways-method-in-class-win32-networkadapterconfiguration)

## Fix

- Windows IP Helper still captures ordinary DHCP state. DHCP addresses and routes stay lease data. Restoration checks DHCP and the independently stored DNS mode and order without waiting for a lease.
- The static path reads running IPv4 addresses and default routes from `ActiveStore` and saves a separate view of `PersistentStore`. `RouteMetric` comes from NetTCPIP and preserves a real zero. Capture performs no reachability test and does not reject a gateway for being outside the configured network. [Microsoft’s Get-NetRoute documentation](https://learn.microsoft.com/powershell/module/nettcpip/get-netroute)
- The original state and intended trial are journaled before writing. A static adapter is tested with `netsh` scoped to `store=active`. Saved IPv4 addresses and gateways are verified before DNS is changed. The candidate readback uses the selected interface’s actual IPv4 route table. [Microsoft’s netsh documentation](https://learn.microsoft.com/windows-server/administration/windows-commands/netsh-interface)
- Disconnect, X, cancellation and crash recovery restore the recorded active static addresses and default routes, then verify both policy stores and DNS. Restoration uses `New-NetRoute` for individual active routes and scoped `netsh` as a fallback. Older recovery records retain their existing restoration path. [Microsoft’s New-NetRoute documentation](https://learn.microsoft.com/powershell/module/nettcpip/new-netroute)

The cached path, ARP discovery, conflict probes and Windows duplicate-address detection continue to govern candidate selection. Successful online verification still gates the one-time browser launch.

## Verification and performance

- **307 core assertions passed**. The connection engine exercised 12 original configurations with simulated network writes. Each case covered journal encoding, discovery, assignment and successful verification, plus disconnect, failed-write rollback and cancellation. Each case also ran in an independent WPF process that restored through the X path and terminated.
- The PowerShell tests ran the real capture and restoration script with mocked Windows calls. The directly reproduced fixture had a missing legacy metric array, six active gateways, metric zero, a saved off-link gateway, multiple IPv4 addresses and incorrect DNS. The test verified both NetTCPIP route restoration and the `netsh` fallback, along with the protection against external edits. Other cases covered a missing active gateway, automatic DNS, an incorrect DHCP lease and APIPA.
- Live read-only checks on Windows 11 exercised physical adapter discovery, IPv4 snapshot readback, selected-interface ARP and HTTPS, and download at **58.40 Mbps**. The read-only profile took **2.31 s** on this run compared with **2.26 s** in the preceding audit. These variable network runs do not measure static assignment or restoration latency. The DHCP path avoids extra PowerShell launches. The static path adds policy-store readbacks within the existing helper processes.
- The release built with zero warnings or errors, retained the administrator manifest, passed the isolated single-EXE resource check and stayed below the size limit. Build and test intermediate directories are separate so the verification manifest cannot leak into a release build.

## Limits

The audit did not perform a real static write or a live hostel connection. Real Windows acceptance of unusual route tuples, timing, and unplug or reboot behavior still require an isolated Ethernet setup. A static configuration with custom managed nondefault routes, dynamic or expiring default routes, anycast or SkipAsSource addresses, or no active static address is stopped before writing. A DHCP adapter with genuine manual IPv4 overrides is also stopped. Each condition is separate from route reachability or internet availability. If either restoration mechanism fails or a saved setting is changed externally, the app retains the recovery record and reports the failure.

## Files

- Configuration and recovery: `Scripts/Adapter.ps1`, `Scripts/RecoveryPolicy.ps1`, `Scripts/Recover.ps1`, `Models/Connection.cs`, `Services/NativeSnapshot.cs`, `Services/WindowsNetworkBackend.cs`, `Services/RecoveryProtection.cs`.
- Regression fixtures: `Scripts/VerifyAdapterScript.ps1`, `Services/OriginalConfigurationVerification.cs`, `Services/RestorationVerification.cs`, `Services/RecoveryVerification.cs`, `Services/ShutdownProcessVerification.cs`, `App.xaml.cs`.
- Packaging and instructions: `build.ps1`, `verify.ps1`, `README.txt`, `AUDIT.md`, and this report.
