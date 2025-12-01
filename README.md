# DNS & Firewall Checker for Valorant

A Windows Forms application to check if domains (especially Riot/Valorant domains) are blocked by your network firewall or DNS settings.

## Features

- **DNS Resolution Check**: Tests if domain names can be resolved to IP addresses
- **Ping Test**: Checks ICMP connectivity to verify network accessibility
- **HTTP/HTTPS Check**: Tests actual web connectivity to domains
- **Pre-loaded Riot Domains**: Comes with common Riot/Valorant domains already listed
- **Color-coded Results**: Easy-to-read visual feedback on domain status

## How to Build

```powershell
dotnet build
```

## How to Run

```powershell
dotnet run
```

Or build and run the executable:

```powershell
dotnet publish -c Release
.\bin\Release\net6.0-windows\publish\DnsChecker.exe
```

## Usage

1. Launch the application
2. The textbox is pre-filled with Riot/Valorant domains (you can add more or modify)
3. Click "Check Domains" button
4. Wait for results to appear
5. Review which domains are accessible vs blocked

## What the Results Mean

- **✓ DNS: Resolved** - Domain name successfully resolved to IP address
- **✗ DNS: Failed** - Domain name couldn't be resolved (likely DNS block)
- **✓ Ping: Success** - Server responds to ICMP packets
- **✗ Ping: Failed** - No ICMP response (may be blocked or server blocks ping)
- **✓ HTTP: Accessible** - Can connect via HTTP/HTTPS
- **✗ HTTP: Not accessible** - Cannot establish HTTP connection (likely firewall block)
- **⚠ STATUS: LIKELY BLOCKED** - Domain is being blocked by firewall/settings
- **✓ STATUS: ACCESSIBLE** - Domain is accessible

## Troubleshooting Valorant Connection Issues

If domains show as blocked on ethernet but work on WiFi:

1. **Network Profile Difference**: WiFi and ethernet may have different firewall rules
2. **Proxy Settings**: Ethernet might be forced through a proxy that blocks gaming traffic
3. **Port Blocking**: Valorant uses specific UDP/TCP ports that may be blocked on ethernet
4. **DNS Server**: Ethernet may use different DNS servers than WiFi

### Recommendations

- Check with IT admin about whitelisting Riot domains
- Request opening necessary ports (Valorant uses ports 80, 443, 5222, 5223, 8088, 8393-8400, 5000-5500, 8180-8181)
- Try using different DNS servers (like 8.8.8.8, 1.1.1.1) if allowed
- Use WiFi for the event if ethernet restrictions can't be changed

## Requirements

- .NET 6.0 or higher
- Windows OS
