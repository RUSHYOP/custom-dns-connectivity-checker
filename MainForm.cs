using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DnsChecker
{
    public class MainForm : Form
    {
        private TabControl tabControl;
        
        // Tab 1: Manual Check
        private TextBox domainsTextBox;
        private Button checkButton;
        private RichTextBox resultsTextBox;
        private ProgressBar progressBar;
        private Label statusLabel;
        
        // Tab 2: Live Monitor
        private RichTextBox monitorResultsTextBox;
        private Button startMonitorButton;
        private Button stopMonitorButton;
        private Button clearMonitorButton;
        private Label monitorStatusLabel;
        private Process? netshProcess;
        private CancellationTokenSource? monitorCancellation;
        private HashSet<string> capturedDomains = new HashSet<string>();
        private Dictionary<string, ConnectionStatus> domainStatuses = new Dictionary<string, ConnectionStatus>();
        
        // Tab 3: Failed Connection Tracker
        private RichTextBox failedConnectionsTextBox;
        private Button startFailedMonitorButton;
        private Button stopFailedMonitorButton;
        private Button clearFailedButton;
        private Button exportFailedButton;
        private Label failedMonitorStatusLabel;
        private CancellationTokenSource? failedMonitorCancellation;
        private Dictionary<string, FailedConnectionInfo> failedConnections = new Dictionary<string, FailedConnectionInfo>();
        private HashSet<string> attemptedConnections = new HashSet<string>();

        public MainForm()
        {
            InitializeComponents();
            LoadRiotDomains();
        }

        private void InitializeComponents()
        {
            this.Text = "DNS & Firewall Checker - Valorant";
            this.Size = new Size(950, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            
            // Create tab control
            tabControl = new TabControl
            {
                Location = new Point(10, 10),
                Size = new Size(920, 690)
            };
            this.Controls.Add(tabControl);
            
            // Create tabs
            TabPage manualTab = new TabPage("Manual Domain Check");
            TabPage monitorTab = new TabPage("Live Network Monitor");
            TabPage failedTab = new TabPage("Failed Connections Tracker");
            
            tabControl.TabPages.Add(manualTab);
            tabControl.TabPages.Add(monitorTab);
            tabControl.TabPages.Add(failedTab);
            
            InitializeManualTab(manualTab);
            InitializeLiveMonitorTab(monitorTab);
            InitializeFailedConnectionsTab(failedTab);
        }
        
        private void InitializeManualTab(TabPage tab)
        {

            // Domain input label
            Label inputLabel = new Label
            {
                Text = "Enter domains to check (one per line):",
                Location = new Point(10, 10),
                Size = new Size(300, 20)
            };
            tab.Controls.Add(inputLabel);

            // Domain input textbox
            domainsTextBox = new TextBox
            {
                Location = new Point(10, 35),
                Size = new Size(880, 150),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9)
            };
            tab.Controls.Add(domainsTextBox);

            // Check button
            checkButton = new Button
            {
                Text = "Check Domains",
                Location = new Point(10, 195),
                Size = new Size(150, 30),
                BackColor = Color.FromArgb(255, 70, 85),
                ForeColor = Color.White
            };
            checkButton.Click += async (s, e) => await CheckDomains();
            tab.Controls.Add(checkButton);

            // Progress bar
            progressBar = new ProgressBar
            {
                Location = new Point(170, 195),
                Size = new Size(720, 30),
                Visible = false
            };
            tab.Controls.Add(progressBar);

            // Results label
            Label resultsLabel = new Label
            {
                Text = "Results:",
                Location = new Point(10, 235),
                Size = new Size(200, 20)
            };
            tab.Controls.Add(resultsLabel);

            // Results textbox
            resultsTextBox = new RichTextBox
            {
                Location = new Point(10, 260),
                Size = new Size(880, 340),
                ReadOnly = true,
                Font = new Font("Consolas", 9),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            tab.Controls.Add(resultsTextBox);

            // Status label
            statusLabel = new Label
            {
                Location = new Point(10, 610),
                Size = new Size(880, 20),
                Text = "Ready"
            };
            tab.Controls.Add(statusLabel);
        }
        
        private void InitializeLiveMonitorTab(TabPage tab)
        {
            // Instructions
            Label instrLabel = new Label
            {
                Text = "Real-time network monitoring - captures connection attempts when you launch Riot/Valorant",
                Location = new Point(10, 10),
                Size = new Size(880, 40),
                Font = new Font("Segoe UI", 9, FontStyle.Italic)
            };
            tab.Controls.Add(instrLabel);
            
            // Start Monitor button
            startMonitorButton = new Button
            {
                Text = "▶ Start Monitoring",
                Location = new Point(10, 55),
                Size = new Size(150, 35),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            startMonitorButton.Click += async (s, e) => await StartMonitoring();
            tab.Controls.Add(startMonitorButton);
            
            // Stop Monitor button
            stopMonitorButton = new Button
            {
                Text = "⬛ Stop Monitoring",
                Location = new Point(170, 55),
                Size = new Size(150, 35),
                BackColor = Color.FromArgb(231, 76, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Enabled = false
            };
            stopMonitorButton.Click += (s, e) => StopMonitoring();
            tab.Controls.Add(stopMonitorButton);
            
            // Clear button
            clearMonitorButton = new Button
            {
                Text = "Clear Results",
                Location = new Point(330, 55),
                Size = new Size(120, 35),
                BackColor = Color.FromArgb(52, 73, 94),
                ForeColor = Color.White
            };
            clearMonitorButton.Click += (s, e) => ClearMonitorResults();
            tab.Controls.Add(clearMonitorButton);
            
            // Monitor status label
            monitorStatusLabel = new Label
            {
                Location = new Point(460, 55),
                Size = new Size(420, 35),
                Text = "Ready to monitor",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(149, 165, 166),
                TextAlign = ContentAlignment.MiddleLeft
            };
            tab.Controls.Add(monitorStatusLabel);
            
            // Results textbox
            monitorResultsTextBox = new RichTextBox
            {
                Location = new Point(10, 100),
                Size = new Size(880, 500),
                ReadOnly = true,
                Font = new Font("Consolas", 9),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            tab.Controls.Add(monitorResultsTextBox);
            
            // Info label
            Label infoLabel = new Label
            {
                Text = "⚠ Run as Administrator for best results. Launch Riot Client AFTER starting monitoring.",
                Location = new Point(10, 610),
                Size = new Size(880, 20),
                ForeColor = Color.Orange,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            tab.Controls.Add(infoLabel);
        }
        
        private void InitializeFailedConnectionsTab(TabPage tab)
        {
            // Title
            Label titleLabel = new Label
            {
                Text = "Failed DNS & Connection Tracker - Riot Client & Valorant",
                Location = new Point(10, 10),
                Size = new Size(880, 25),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 70, 85)
            };
            tab.Controls.Add(titleLabel);
            
            // Instructions
            Label instrLabel = new Label
            {
                Text = "Tracks ONLY failed DNS lookups and blocked connections when launching Riot/Valorant",
                Location = new Point(10, 40),
                Size = new Size(880, 20),
                Font = new Font("Segoe UI", 9, FontStyle.Italic),
                ForeColor = Color.FromArgb(189, 195, 199)
            };
            tab.Controls.Add(instrLabel);
            
            // Start Monitor button
            startFailedMonitorButton = new Button
            {
                Text = "▶ Start Tracking Failed Connections",
                Location = new Point(10, 70),
                Size = new Size(220, 35),
                BackColor = Color.FromArgb(231, 76, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            startFailedMonitorButton.Click += async (s, e) => await StartFailedConnectionMonitoring();
            tab.Controls.Add(startFailedMonitorButton);
            
            // Stop Monitor button
            stopFailedMonitorButton = new Button
            {
                Text = "⬛ Stop Tracking",
                Location = new Point(240, 70),
                Size = new Size(150, 35),
                BackColor = Color.FromArgb(52, 73, 94),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Enabled = false
            };
            stopFailedMonitorButton.Click += (s, e) => StopFailedConnectionMonitoring();
            tab.Controls.Add(stopFailedMonitorButton);
            
            // Clear button
            clearFailedButton = new Button
            {
                Text = "Clear",
                Location = new Point(400, 70),
                Size = new Size(100, 35),
                BackColor = Color.FromArgb(52, 73, 94),
                ForeColor = Color.White
            };
            clearFailedButton.Click += (s, e) => ClearFailedResults();
            tab.Controls.Add(clearFailedButton);
            
            // Export button
            exportFailedButton = new Button
            {
                Text = "Export to File",
                Location = new Point(510, 70),
                Size = new Size(130, 35),
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White
            };
            exportFailedButton.Click += (s, e) => ExportFailedConnections();
            tab.Controls.Add(exportFailedButton);
            
            // Monitor status label
            failedMonitorStatusLabel = new Label
            {
                Location = new Point(10, 115),
                Size = new Size(880, 25),
                Text = "Ready - Click Start and then launch Riot Client/Valorant",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(149, 165, 166),
                TextAlign = ContentAlignment.MiddleLeft
            };
            tab.Controls.Add(failedMonitorStatusLabel);
            
            // Results textbox
            failedConnectionsTextBox = new RichTextBox
            {
                Location = new Point(10, 150),
                Size = new Size(880, 430),
                ReadOnly = true,
                Font = new Font("Consolas", 9),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            tab.Controls.Add(failedConnectionsTextBox);
            
            // Info label
            Label infoLabel = new Label
            {
                Text = "⚠ Must run as Administrator. Only FAILED connections will be shown here.",
                Location = new Point(10, 590),
                Size = new Size(880, 40),
                ForeColor = Color.Orange,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            tab.Controls.Add(infoLabel);
        }

        private void LoadRiotDomains()
        {
            // Common Riot/Valorant domains
            string defaultDomains = @"riot.com
riotgames.com
playvalorant.com
valorant-api.com
auth.riotgames.com
clientconfig.rpg.riotgames.com
shared.na.a.pvp.net
shared.eu.a.pvp.net
shared.ap.a.pvp.net
wr.leagueoflegends.com
riot-geo.pas.si.riotgames.com
account.riotgames.com
entitlements.auth.riotgames.com
player-platform.api.riotgames.com
pd.na2.a.pvp.net
pd.ap1.a.pvp.net
pd.eu1.a.pvp.net
glz-na-1.na.a.pvp.net
glz-eu-1.eu.a.pvp.net
glz-ap-1.ap.a.pvp.net";
            
            domainsTextBox.Text = defaultDomains;
        }

        private async Task CheckDomains()
        {
            var domains = domainsTextBox.Lines
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => line.Trim())
                .ToList();

            if (domains.Count == 0)
            {
                MessageBox.Show("Please enter at least one domain.", "No Domains", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            checkButton.Enabled = false;
            progressBar.Visible = true;
            progressBar.Maximum = domains.Count;
            progressBar.Value = 0;
            resultsTextBox.Clear();

            AppendColoredText("Starting DNS and connectivity checks...\n\n", Color.Cyan);

            var results = new List<DomainCheckResult>();

            foreach (var domain in domains)
            {
                statusLabel.Text = $"Checking: {domain}";
                var result = await CheckDomain(domain);
                results.Add(result);
                DisplayResult(result);
                progressBar.Value++;
            }

            // Summary
            AppendColoredText("\n=== SUMMARY ===\n", Color.Yellow);
            int blocked = results.Count(r => r.IsBlocked);
            int accessible = results.Count(r => !r.IsBlocked);
            
            AppendColoredText($"Total: {results.Count} | ", Color.White);
            AppendColoredText($"Accessible: {accessible} | ", Color.LightGreen);
            AppendColoredText($"Blocked: {blocked}\n", Color.Red);

            if (blocked > 0)
            {
                AppendColoredText("\n⚠ Some domains are blocked. This may prevent Valorant from working properly on ethernet.\n", Color.Orange);
            }

            checkButton.Enabled = true;
            progressBar.Visible = false;
            statusLabel.Text = "Check complete";
        }

        private async Task<DomainCheckResult> CheckDomain(string domain)
        {
            var result = new DomainCheckResult { Domain = domain };

            try
            {
                // DNS Resolution test
                var hostEntry = await Dns.GetHostEntryAsync(domain);
                result.DnsResolved = true;
                result.IpAddresses = hostEntry.AddressList.Select(ip => ip.ToString()).ToList();

                // Ping test
                using (var ping = new Ping())
                {
                    try
                    {
                        var reply = await ping.SendPingAsync(domain, 3000);
                        result.PingSuccess = reply.Status == IPStatus.Success;
                        result.ResponseTime = reply.RoundtripTime;
                    }
                    catch
                    {
                        result.PingSuccess = false;
                    }
                }

                // HTTP/HTTPS connectivity test
                using (var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) })
                {
                    try
                    {
                        var response = await httpClient.GetAsync($"https://{domain}");
                        result.HttpAccessible = true;
                        result.HttpStatusCode = (int)response.StatusCode;
                    }
                    catch (HttpRequestException)
                    {
                        result.HttpAccessible = false;
                    }
                    catch (TaskCanceledException)
                    {
                        result.HttpAccessible = false;
                        result.Notes = "Connection timeout";
                    }
                }

                // Determine if blocked
                result.IsBlocked = result.DnsResolved && (!result.PingSuccess && !result.HttpAccessible);
            }
            catch (SocketException ex)
            {
                result.DnsResolved = false;
                result.IsBlocked = true;
                result.Notes = $"DNS failed: {ex.SocketErrorCode}";
            }
            catch (Exception ex)
            {
                result.IsBlocked = true;
                result.Notes = $"Error: {ex.Message}";
            }

            return result;
        }

        private void DisplayResult(DomainCheckResult result)
        {
            AppendColoredText($"[{result.Domain}]\n", Color.White, true);
            
            // DNS Status
            if (result.DnsResolved)
            {
                AppendColoredText("  ✓ DNS: Resolved", Color.LightGreen);
                if (result.IpAddresses.Any())
                    AppendColoredText($" → {string.Join(", ", result.IpAddresses.Take(2))}\n", Color.Gray);
                else
                    AppendColoredText("\n", Color.Gray);
            }
            else
            {
                AppendColoredText("  ✗ DNS: Failed\n", Color.Red);
            }

            // Ping Status
            if (result.PingSuccess)
                AppendColoredText($"  ✓ Ping: Success ({result.ResponseTime}ms)\n", Color.LightGreen);
            else
                AppendColoredText("  ✗ Ping: Failed\n", Color.Orange);

            // HTTP Status
            if (result.HttpAccessible)
                AppendColoredText($"  ✓ HTTP: Accessible (Status: {result.HttpStatusCode})\n", Color.LightGreen);
            else
                AppendColoredText("  ✗ HTTP: Not accessible\n", Color.Orange);

            // Overall Status
            if (result.IsBlocked)
                AppendColoredText("  ⚠ STATUS: LIKELY BLOCKED\n", Color.Red, true);
            else
                AppendColoredText("  ✓ STATUS: ACCESSIBLE\n", Color.LightGreen, true);

            if (!string.IsNullOrEmpty(result.Notes))
                AppendColoredText($"  Note: {result.Notes}\n", Color.Yellow);

            AppendColoredText("\n", Color.White);
        }

        private void AppendColoredText(string text, Color color, bool bold = false)
        {
            resultsTextBox.SelectionStart = resultsTextBox.TextLength;
            resultsTextBox.SelectionLength = 0;
            resultsTextBox.SelectionColor = color;
            resultsTextBox.SelectionFont = new Font(resultsTextBox.Font, bold ? FontStyle.Bold : FontStyle.Regular);
            resultsTextBox.AppendText(text);
            resultsTextBox.SelectionColor = resultsTextBox.ForeColor;
        }
        
        private async Task StartMonitoring()
        {
            startMonitorButton.Enabled = false;
            stopMonitorButton.Enabled = true;
            capturedDomains.Clear();
            domainStatuses.Clear();
            
            AppendMonitorText("╔═══════════════════════════════════════════════════════════════╗\n", Color.Cyan);
            AppendMonitorText("║  NETWORK MONITORING STARTED - Launch Riot/Valorant Now!      ║\n", Color.Cyan, true);
            AppendMonitorText("╚═══════════════════════════════════════════════════════════════╝\n\n", Color.Cyan);
            AppendMonitorText($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n", Color.Gray);
            
            monitorStatusLabel.Text = "🔴 MONITORING ACTIVE - Capturing network traffic...";
            monitorStatusLabel.ForeColor = Color.LimeGreen;
            
            monitorCancellation = new CancellationTokenSource();
            
            // Start monitoring network connections
            _ = Task.Run(() => MonitorNetworkConnections(monitorCancellation.Token));
        }
        
        private void StopMonitoring()
        {
            monitorCancellation?.Cancel();
            startMonitorButton.Enabled = true;
            stopMonitorButton.Enabled = false;
            monitorStatusLabel.Text = "⚫ Monitoring stopped";
            monitorStatusLabel.ForeColor = Color.FromArgb(149, 165, 166);
            
            AppendMonitorText($"\n\nMonitoring stopped at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n", Color.Gray);
            AppendMonitorText("\n═══════════════════════ SUMMARY ═══════════════════════════\n\n", Color.Yellow);
            
            if (domainStatuses.Count > 0)
            {
                int successful = domainStatuses.Count(d => d.Value == ConnectionStatus.Success);
                int failed = domainStatuses.Count(d => d.Value == ConnectionStatus.Failed);
                int pending = domainStatuses.Count(d => d.Value == ConnectionStatus.Pending);
                
                AppendMonitorText($"Total Domains Detected: {domainStatuses.Count}\n", Color.White);
                AppendMonitorText($"  ✓ Successful Connections: {successful}\n", Color.LightGreen);
                AppendMonitorText($"  ✗ Failed Connections: {failed}\n", Color.Red);
                AppendMonitorText($"  ⏳ Pending/Unknown: {pending}\n\n", Color.Orange);
                
                if (failed > 0)
                {
                    AppendMonitorText("⚠ BLOCKED/FAILED DOMAINS:\n", Color.Red, true);
                    foreach (var domain in domainStatuses.Where(d => d.Value == ConnectionStatus.Failed))
                    {
                        AppendMonitorText($"  • {domain.Key}\n", Color.Red);
                    }
                }
            }
            else
            {
                AppendMonitorText("No domains captured. Make sure you launched Riot/Valorant while monitoring.\n", Color.Orange);
            }
        }
        
        private void ClearMonitorResults()
        {
            monitorResultsTextBox.Clear();
            capturedDomains.Clear();
            domainStatuses.Clear();
        }
        
        private async Task MonitorNetworkConnections(CancellationToken cancellationToken)
        {
            var riotProcesses = new[] { "RiotClientServices", "VALORANT-Win64-Shipping", "RiotClientUx", "LeagueClient" };
            var seenConnections = new HashSet<string>();
            
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Get all TCP connections
                    var properties = IPGlobalProperties.GetIPGlobalProperties();
                    var connections = properties.GetActiveTcpConnections();
                    
                    foreach (var conn in connections)
                    {
                        if (cancellationToken.IsCancellationRequested) break;
                        
                        try
                        {
                            // Get process info for this connection
                            var processId = GetProcessIdForConnection(conn);
                            if (processId > 0)
                            {
                                try
                                {
                                    var process = Process.GetProcessById(processId);
                                    var processName = process.ProcessName;
                                    
                                    // Check if it's a Riot process
                                    if (riotProcesses.Any(rp => processName.Contains(rp, StringComparison.OrdinalIgnoreCase)))
                                    {
                                        var remoteEndpoint = conn.RemoteEndPoint.Address.ToString();
                                        var connectionKey = $"{remoteEndpoint}:{conn.RemoteEndPoint.Port}";
                                        
                                        if (!seenConnections.Contains(connectionKey))
                                        {
                                            seenConnections.Add(connectionKey);
                                            
                                            // Try to resolve hostname
                                            _ = Task.Run(async () =>
                                            {
                                                try
                                                {
                                                    var hostEntry = await Dns.GetHostEntryAsync(conn.RemoteEndPoint.Address);
                                                    var hostname = hostEntry.HostName;
                                                    
                                                    // Extract domain
                                                    var domain = ExtractDomain(hostname);
                                                    
                                                    if (!string.IsNullOrEmpty(domain) && !capturedDomains.Contains(domain))
                                                    {
                                                        capturedDomains.Add(domain);
                                                        
                                                        var status = conn.State == TcpState.Established 
                                                            ? ConnectionStatus.Success 
                                                            : ConnectionStatus.Pending;
                                                        
                                                        domainStatuses[domain] = status;
                                                        
                                                        this.Invoke((MethodInvoker)delegate
                                                        {
                                                            var statusColor = status == ConnectionStatus.Success ? Color.LightGreen : Color.Yellow;
                                                            var statusIcon = status == ConnectionStatus.Success ? "✓" : "⏳";
                                                            var stateText = conn.State.ToString();
                                                            
                                                            AppendMonitorText($"[{DateTime.Now:HH:mm:ss}] ", Color.Gray);
                                                            AppendMonitorText($"{statusIcon} ", statusColor);
                                                            AppendMonitorText($"{domain}", Color.White, true);
                                                            AppendMonitorText($" → {remoteEndpoint}:{conn.RemoteEndPoint.Port} ", Color.Cyan);
                                                            AppendMonitorText($"[{stateText}] ", statusColor);
                                                            AppendMonitorText($"({processName})\n", Color.Gray);
                                                        });
                                                    }
                                                    
                                                    // Update status if changed
                                                    if (!string.IsNullOrEmpty(domain) && domainStatuses.ContainsKey(domain))
                                                    {
                                                        if (conn.State == TcpState.Closed || conn.State == TcpState.CloseWait)
                                                        {
                                                            if (domainStatuses[domain] != ConnectionStatus.Success)
                                                            {
                                                                domainStatuses[domain] = ConnectionStatus.Failed;
                                                                this.Invoke((MethodInvoker)delegate
                                                                {
                                                                    AppendMonitorText($"[{DateTime.Now:HH:mm:ss}] ", Color.Gray);
                                                                    AppendMonitorText($"✗ Connection to ", Color.Red);
                                                                    AppendMonitorText($"{domain}", Color.Red, true);
                                                                    AppendMonitorText($" FAILED/CLOSED\n", Color.Red);
                                                                });
                                                            }
                                                        }
                                                        else if (conn.State == TcpState.Established && domainStatuses[domain] == ConnectionStatus.Pending)
                                                        {
                                                            domainStatuses[domain] = ConnectionStatus.Success;
                                                        }
                                                    }
                                                }
                                                catch { }
                                            }, cancellationToken);
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                        catch { }
                    }
                    
                    await Task.Delay(500, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Continue monitoring even on errors
                    await Task.Delay(1000, cancellationToken);
                }
            }
        }
        
        private int GetProcessIdForConnection(TcpConnectionInformation conn)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "netstat",
                    Arguments = "-ano",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                using (var process = Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        var output = process.StandardOutput.ReadToEnd();
                        var localPort = conn.LocalEndPoint.Port;
                        var remotePort = conn.RemoteEndPoint.Port;
                        
                        var lines = output.Split('\n');
                        foreach (var line in lines)
                        {
                            if (line.Contains($":{localPort}") && line.Contains($":{remotePort}"))
                            {
                                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                                if (parts.Length > 4 && int.TryParse(parts[^1], out int pid))
                                {
                                    return pid;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            
            return 0;
        }
        
        private string ExtractDomain(string hostname)
        {
            if (string.IsNullOrEmpty(hostname)) return "";
            
            // Remove common prefixes
            hostname = hostname.ToLower().Trim();
            
            // Filter for Riot-related domains
            var riotKeywords = new[] { "riot", "valorant", "pvp.net", "leagueoflegends", "rgpub", "rso" };
            if (!riotKeywords.Any(k => hostname.Contains(k)))
            {
                return ""; // Ignore non-Riot domains
            }
            
            // Extract base domain
            var parts = hostname.Split('.');
            if (parts.Length >= 2)
            {
                return string.Join(".", parts.TakeLast(Math.Min(3, parts.Length)));
            }
            
            return hostname;
        }
        
        private void AppendMonitorText(string text, Color color, bool bold = false)
        {
            if (monitorResultsTextBox.InvokeRequired)
            {
                monitorResultsTextBox.Invoke((MethodInvoker)delegate
                {
                    AppendMonitorText(text, color, bold);
                });
                return;
            }
            
            monitorResultsTextBox.SelectionStart = monitorResultsTextBox.TextLength;
            monitorResultsTextBox.SelectionLength = 0;
            monitorResultsTextBox.SelectionColor = color;
            monitorResultsTextBox.SelectionFont = new Font(monitorResultsTextBox.Font, bold ? FontStyle.Bold : FontStyle.Regular);
            monitorResultsTextBox.AppendText(text);
            monitorResultsTextBox.SelectionColor = monitorResultsTextBox.ForeColor;
            monitorResultsTextBox.ScrollToCaret();
        }
        
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            monitorCancellation?.Cancel();
            failedMonitorCancellation?.Cancel();
            base.OnFormClosing(e);
        }
        
        // Failed Connection Monitoring Methods
        private async Task StartFailedConnectionMonitoring()
        {
            startFailedMonitorButton.Enabled = false;
            stopFailedMonitorButton.Enabled = true;
            failedConnections.Clear();
            attemptedConnections.Clear();
            
            AppendFailedText("╔═══════════════════════════════════════════════════════════════╗\n", Color.Red);
            AppendFailedText("║     FAILED CONNECTION TRACKER STARTED                         ║\n", Color.Red, true);
            AppendFailedText("╚═══════════════════════════════════════════════════════════════╝\n\n", Color.Red);
            AppendFailedText($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n", Color.Gray);
            AppendFailedText("Waiting for Riot Client/Valorant to launch...\n\n", Color.Yellow);
            AppendFailedText("This tracker will display:\n", Color.Cyan);
            AppendFailedText("  • DNS lookup failures\n", Color.White);
            AppendFailedText("  • Connection timeouts\n", Color.White);
            AppendFailedText("  • Refused connections\n", Color.White);
            AppendFailedText("  • Blocked endpoints\n\n", Color.White);
            AppendFailedText("════════════════════════ MONITORING ════════════════════════\n\n", Color.Cyan);
            
            failedMonitorStatusLabel.Text = "🔴 TRACKING ACTIVE - Monitoring for failed connections...";
            failedMonitorStatusLabel.ForeColor = Color.Red;
            
            failedMonitorCancellation = new CancellationTokenSource();
            
            // Start multiple monitoring tasks
            _ = Task.Run(() => MonitorFailedConnections(failedMonitorCancellation.Token));
            _ = Task.Run(() => MonitorDnsFailures(failedMonitorCancellation.Token));
            _ = Task.Run(() => MonitorProcessConnections(failedMonitorCancellation.Token));
        }
        
        private void StopFailedConnectionMonitoring()
        {
            failedMonitorCancellation?.Cancel();
            startFailedMonitorButton.Enabled = true;
            stopFailedMonitorButton.Enabled = false;
            failedMonitorStatusLabel.Text = "⚫ Tracking stopped";
            failedMonitorStatusLabel.ForeColor = Color.FromArgb(149, 165, 166);
            
            AppendFailedText($"\n\n═══════════════════════ STOPPED ═══════════════════════════\n", Color.Yellow);
            AppendFailedText($"Stopped at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n", Color.Gray);
            
            if (failedConnections.Count > 0)
            {
                AppendFailedText("╔═══════════════════════════════════════════════════════════════╗\n", Color.Red);
                AppendFailedText("║              SUMMARY OF FAILED CONNECTIONS                    ║\n", Color.Red, true);
                AppendFailedText("╚═══════════════════════════════════════════════════════════════╝\n\n", Color.Red);
                
                AppendFailedText($"Total Failed Connections: {failedConnections.Count}\n\n", Color.White, true);
                
                foreach (var failure in failedConnections.OrderBy(f => f.Value.FirstSeen))
                {
                    AppendFailedText($"• {failure.Key}\n", Color.Red, true);
                    AppendFailedText($"  Reason: {failure.Value.FailureReason}\n", Color.Orange);
                    AppendFailedText($"  First Seen: {failure.Value.FirstSeen:HH:mm:ss}\n", Color.Gray);
                    AppendFailedText($"  Attempt Count: {failure.Value.AttemptCount}\n", Color.Gray);
                    if (!string.IsNullOrEmpty(failure.Value.IpAddress))
                        AppendFailedText($"  IP: {failure.Value.IpAddress}\n", Color.Cyan);
                    if (!string.IsNullOrEmpty(failure.Value.Process))
                        AppendFailedText($"  Process: {failure.Value.Process}\n", Color.Yellow);
                    AppendFailedText("\n", Color.White);
                }
                
                AppendFailedText("\n⚠ These domains/IPs could not be reached by Riot/Valorant.\n", Color.Orange, true);
                AppendFailedText("This may indicate network blocking or firewall restrictions.\n", Color.Orange);
            }
            else
            {
                AppendFailedText("✓ No failed connections detected!\n", Color.LimeGreen, true);
                AppendFailedText("All connection attempts were successful.\n", Color.LimeGreen);
            }
        }
        
        private void ClearFailedResults()
        {
            failedConnectionsTextBox.Clear();
            failedConnections.Clear();
            attemptedConnections.Clear();
        }
        
        private void ExportFailedConnections()
        {
            if (failedConnections.Count == 0)
            {
                MessageBox.Show("No failed connections to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            
            using (var saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "Text Files (*.txt)|*.txt|CSV Files (*.csv)|*.csv";
                saveDialog.FileName = $"FailedConnections_{DateTime.Now:yyyyMMdd_HHmmss}";
                
                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine("=== FAILED CONNECTIONS REPORT ===");
                        sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        sb.AppendLine($"Total Failed: {failedConnections.Count}");
                        sb.AppendLine();
                        
                        if (saveDialog.FileName.EndsWith(".csv"))
                        {
                            sb.AppendLine("Domain/IP,Failure Reason,First Seen,Attempts,IP Address,Process");
                            foreach (var failure in failedConnections.OrderBy(f => f.Value.FirstSeen))
                            {
                                sb.AppendLine($"\"{failure.Key}\",\"{failure.Value.FailureReason}\",\"{failure.Value.FirstSeen:yyyy-MM-dd HH:mm:ss}\",{failure.Value.AttemptCount},\"{failure.Value.IpAddress}\",\"{failure.Value.Process}\"");
                            }
                        }
                        else
                        {
                            foreach (var failure in failedConnections.OrderBy(f => f.Value.FirstSeen))
                            {
                                sb.AppendLine($"Domain/IP: {failure.Key}");
                                sb.AppendLine($"  Reason: {failure.Value.FailureReason}");
                                sb.AppendLine($"  First Seen: {failure.Value.FirstSeen:HH:mm:ss}");
                                sb.AppendLine($"  Attempts: {failure.Value.AttemptCount}");
                                if (!string.IsNullOrEmpty(failure.Value.IpAddress))
                                    sb.AppendLine($"  IP: {failure.Value.IpAddress}");
                                if (!string.IsNullOrEmpty(failure.Value.Process))
                                    sb.AppendLine($"  Process: {failure.Value.Process}");
                                sb.AppendLine();
                            }
                        }
                        
                        File.WriteAllText(saveDialog.FileName, sb.ToString());
                        MessageBox.Show($"Failed connections exported to:\n{saveDialog.FileName}", "Export Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error exporting: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
        
        private async Task MonitorFailedConnections(CancellationToken cancellationToken)
        {
            var riotProcesses = new[] { "RiotClientServices", "VALORANT-Win64-Shipping", "RiotClientUx", "RiotClientCrashHandler" };
            
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var properties = IPGlobalProperties.GetIPGlobalProperties();
                    var connections = properties.GetActiveTcpConnections();
                    
                    foreach (var conn in connections)
                    {
                        if (cancellationToken.IsCancellationRequested) break;
                        
                        try
                        {
                            var processId = GetProcessIdForConnection(conn);
                            if (processId > 0)
                            {
                                try
                                {
                                    var process = Process.GetProcessById(processId);
                                    var processName = process.ProcessName;
                                    
                                    if (riotProcesses.Any(rp => processName.Contains(rp, StringComparison.OrdinalIgnoreCase)))
                                    {
                                        // Check for failed states
                                        if (conn.State == TcpState.Closed || 
                                            conn.State == TcpState.CloseWait ||
                                            conn.State == TcpState.Closing ||
                                            conn.State == TcpState.TimeWait)
                                        {
                                            var endpoint = $"{conn.RemoteEndPoint.Address}:{conn.RemoteEndPoint.Port}";
                                            
                                            if (!attemptedConnections.Contains(endpoint))
                                            {
                                                attemptedConnections.Add(endpoint);
                                                
                                                _ = Task.Run(async () =>
                                                {
                                                    try
                                                    {
                                                        var hostEntry = await Dns.GetHostEntryAsync(conn.RemoteEndPoint.Address);
                                                        var hostname = hostEntry.HostName;
                                                        var domain = ExtractDomain(hostname);
                                                        
                                                        if (!string.IsNullOrEmpty(domain))
                                                        {
                                                            RecordFailedConnection(domain, 
                                                                $"Connection {conn.State}", 
                                                                conn.RemoteEndPoint.Address.ToString(),
                                                                processName);
                                                        }
                                                    }
                                                    catch
                                                    {
                                                        RecordFailedConnection(endpoint, 
                                                            $"Connection {conn.State} (DNS resolution failed)", 
                                                            conn.RemoteEndPoint.Address.ToString(),
                                                            processName);
                                                    }
                                                }, cancellationToken);
                                            }
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                        catch { }
                    }
                    
                    await Task.Delay(1000, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    await Task.Delay(2000, cancellationToken);
                }
            }
        }
        
        private async Task MonitorDnsFailures(CancellationToken cancellationToken)
        {
            // This monitors DNS resolution failures for common Riot domains
            var riotDomains = new[]
            {
                "riot.com", "riotgames.com", "playvalorant.com",
                "auth.riotgames.com", "clientconfig.rpg.riotgames.com",
                "shared.na.a.pvp.net", "shared.eu.a.pvp.net", "shared.ap.a.pvp.net",
                "pd.na2.a.pvp.net", "pd.eu1.a.pvp.net", "pd.ap1.a.pvp.net",
                "glz-na-1.na.a.pvp.net", "glz-eu-1.eu.a.pvp.net", "glz-ap-1.ap.a.pvp.net",
                "valorant.secure.dyn.riotcdn.net", "riot-geo.pas.si.riotgames.com"
            };
            
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Check if Riot processes are running
                    var riotProcessRunning = Process.GetProcesses()
                        .Any(p => p.ProcessName.Contains("Riot", StringComparison.OrdinalIgnoreCase) || 
                                  p.ProcessName.Contains("VALORANT", StringComparison.OrdinalIgnoreCase));
                    
                    if (riotProcessRunning)
                    {
                        foreach (var domain in riotDomains)
                        {
                            if (cancellationToken.IsCancellationRequested) break;
                            
                            try
                            {
                                var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                                await Dns.GetHostEntryAsync(domain).WaitAsync(cts.Token);
                            }
                            catch (SocketException ex)
                            {
                                RecordFailedConnection(domain, $"DNS Resolution Failed: {ex.SocketErrorCode}", "", "DNS Query");
                            }
                            catch (TimeoutException)
                            {
                                RecordFailedConnection(domain, "DNS Timeout", "", "DNS Query");
                            }
                            catch { }
                        }
                    }
                    
                    await Task.Delay(5000, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    await Task.Delay(5000, cancellationToken);
                }
            }
        }
        
        private async Task MonitorProcessConnections(CancellationToken cancellationToken)
        {
            var riotProcesses = new[] { "RiotClientServices", "VALORANT-Win64-Shipping", "RiotClientUx" };
            var checkedEndpoints = new HashSet<string>();
            
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    foreach (var processName in riotProcesses)
                    {
                        if (cancellationToken.IsCancellationRequested) break;
                        
                        var processes = Process.GetProcessesByName(processName);
                        if (processes.Length > 0)
                        {
                            // Process is running - check for connection issues
                            await Task.Delay(1000, cancellationToken);
                        }
                    }
                    
                    await Task.Delay(2000, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    await Task.Delay(2000, cancellationToken);
                }
            }
        }
        
        private void RecordFailedConnection(string target, string reason, string ipAddress, string process)
        {
            if (!failedConnections.ContainsKey(target))
            {
                failedConnections[target] = new FailedConnectionInfo
                {
                    Target = target,
                    FailureReason = reason,
                    FirstSeen = DateTime.Now,
                    IpAddress = ipAddress,
                    Process = process,
                    AttemptCount = 1
                };
                
                this.Invoke((MethodInvoker)delegate
                {
                    AppendFailedText($"[{DateTime.Now:HH:mm:ss}] ", Color.Gray);
                    AppendFailedText("✗ FAILED: ", Color.Red, true);
                    AppendFailedText($"{target}\n", Color.White, true);
                    AppendFailedText($"   Reason: {reason}\n", Color.Orange);
                    if (!string.IsNullOrEmpty(ipAddress))
                        AppendFailedText($"   IP: {ipAddress}\n", Color.Cyan);
                    if (!string.IsNullOrEmpty(process))
                        AppendFailedText($"   Process: {process}\n", Color.Yellow);
                    AppendFailedText("\n", Color.White);
                });
            }
            else
            {
                failedConnections[target].AttemptCount++;
                failedConnections[target].LastSeen = DateTime.Now;
            }
        }
        
        private void AppendFailedText(string text, Color color, bool bold = false)
        {
            if (failedConnectionsTextBox.InvokeRequired)
            {
                failedConnectionsTextBox.Invoke((MethodInvoker)delegate
                {
                    AppendFailedText(text, color, bold);
                });
                return;
            }
            
            failedConnectionsTextBox.SelectionStart = failedConnectionsTextBox.TextLength;
            failedConnectionsTextBox.SelectionLength = 0;
            failedConnectionsTextBox.SelectionColor = color;
            failedConnectionsTextBox.SelectionFont = new Font(failedConnectionsTextBox.Font, bold ? FontStyle.Bold : FontStyle.Regular);
            failedConnectionsTextBox.AppendText(text);
            failedConnectionsTextBox.SelectionColor = failedConnectionsTextBox.ForeColor;
            failedConnectionsTextBox.ScrollToCaret();
        }
    }
    
    public class FailedConnectionInfo
    {
        public string Target { get; set; } = "";
        public string FailureReason { get; set; } = "";
        public DateTime FirstSeen { get; set; }
        public DateTime LastSeen { get; set; }
        public string IpAddress { get; set; } = "";
        public string Process { get; set; } = "";
        public int AttemptCount { get; set; }
    }
    
    public enum ConnectionStatus
    {
        Pending,
        Success,
        Failed
    }

    public class DomainCheckResult
    {
        public string Domain { get; set; } = "";
        public bool DnsResolved { get; set; }
        public List<string> IpAddresses { get; set; } = new List<string>();
        public bool PingSuccess { get; set; }
        public long ResponseTime { get; set; }
        public bool HttpAccessible { get; set; }
        public int HttpStatusCode { get; set; }
        public bool IsBlocked { get; set; }
        public string Notes { get; set; } = "";
    }
}
