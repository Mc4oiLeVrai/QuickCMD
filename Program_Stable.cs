using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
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
                if(ar=="/dino"){ApplyTheme(themes[curTheme]);RunDino();return;}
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
                               "Themes", "A propos" };
            string[] userItems = { "Systeme & Gaming", "Reseau & Internet", "Fun / Cyber / Jeux", "Dev & Minecraft",
                               "Themes", "A propos" };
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
                else if(i==4)MenuDevMC(); else if(i==5)MenuThemes(); else if(i==6)ShowAbout();
            } else {
                if(i==0)MenuSysGame(); else if(i==1)MenuNetwork(); else if(i==2)MenuFun();
                else if(i==3)MenuDevMC(); else if(i==4)MenuThemes(); else if(i==5)ShowAbout();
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
                try { File.AppendAllText(appDir+"\\osint_history.txt",DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" | SiteAnalyzer | "+url+" | "+report+"\n"); } catch {}
                Console.Write("\n  [S] Sauvegarder  [Enter] Ignorer  > ");
                if(Console.ReadLine().ToLower()=="s") {
                    string dir=appDir+"\\reports"; Directory.CreateDirectory(dir);
                    File.WriteAllText(dir+"\\site_"+new Uri(url).Host.Replace(".","_")+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt", report);
                    Console.Write("  Sauvegarde: "); Console.ForegroundColor=ConsoleColor.Cyan; Console.WriteLine("OK"); Re();
                }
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

        // ================================================================

        // ================================================================

        // ================================================================

        // ================================================================

        // ================================================================

        //  OSINT Helpers
    }
}
