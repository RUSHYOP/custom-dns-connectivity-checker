# Failed Connections Tracker Guide

## Overview
The **Failed Connections Tracker** is a new feature that monitors and records DNS lookup failures and blocked connections when you launch Riot Client and Valorant.

## How to Use

### Step 1: Run as Administrator
⚠ **Important**: The application MUST be run as Administrator for proper monitoring.

1. Right-click on DNS Checker
2. Select "Run as Administrator"

### Step 2: Start Tracking
1. Open the **"Failed Connections Tracker"** tab (3rd tab)
2. Click **"▶ Start Tracking Failed Connections"**
3. Wait for the monitoring to begin (you'll see a confirmation message)

### Step 3: Launch Riot Client/Valorant
1. **While the tracker is running**, launch Riot Client
2. Launch Valorant
3. Let them run for 30-60 seconds to capture connection attempts

### Step 4: Review Results
The tracker will display ONLY failed connections:
- ✗ DNS lookup failures
- ✗ Connection timeouts
- ✗ Refused connections
- ✗ Blocked endpoints

Each failure shows:
- **Domain/IP**: The target that failed
- **Reason**: Why it failed (DNS error, timeout, etc.)
- **IP Address**: The resolved IP (if available)
- **Process**: Which Riot process tried to connect
- **Timestamp**: When it was first detected

### Step 5: Stop and Export
1. Click **"⬛ Stop Tracking"** to stop monitoring
2. Review the summary of all failed connections
3. Click **"Export to File"** to save the list as TXT or CSV

## What the Results Mean

### If you see failed connections:
- These domains/IPs could not be reached by Riot/Valorant
- Your network or firewall may be blocking them
- This could cause connection issues or prevent the game from launching

### If you see NO failed connections:
- ✓ All connection attempts were successful
- Your network is properly configured for Riot/Valorant

## Common Failed Connections

Typical Riot/Valorant domains that might appear if blocked:
- `auth.riotgames.com` - Authentication services
- `clientconfig.rpg.riotgames.com` - Client configuration
- `*.pvp.net` - Player platform services
- `glz-*.a.pvp.net` - Game server endpoints
- `pd.*.a.pvp.net` - Player data services
- `valorant.secure.dyn.riotcdn.net` - Content delivery

## Troubleshooting

### No connections detected
- Make sure you're running as Administrator
- Launch Riot Client AFTER starting the tracker
- Keep the tracker running while Riot/Valorant initializes

### Too many false positives
- Some failed connections are normal (fallback servers, legacy endpoints)
- Focus on repeatedly failing critical domains like auth.riotgames.com

## Other Features

The application has 3 tabs:

1. **Manual Domain Check**: Test specific domains for accessibility
2. **Live Network Monitor**: View all connection attempts (successful and failed)
3. **Failed Connections Tracker**: View ONLY failed connections ⭐ NEW

## Tips

- Run the tracker BEFORE launching Riot Client for best results
- Export the results if you need to share them with support
- Use the "Clear" button between test runs
- The tracker automatically filters for Riot-related connections only
