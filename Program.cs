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
using System.Threading;

namespace QuickCMD
{
    static class Program
    {
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int n);
        [DllImport("kernel32.dll")] static extern bool SetConsoleTextAttribute(IntPtr h, ushort w);
        [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h, out uint m);
        [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr h, uint m);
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
        static Thread discordThread;
        static bool discordRunning = false;
        static string discordClientId = "1508202050159251506";
        static string webhookUrl = "";
        static string discordBtn1L = "GitHub";
        static string discordBtn1U = "https://github.com/quickcmd/quickcmd";
        static string discordBtn2L = "";
        static string discordBtn2U = "";
        static string autoUpdateUrl = "https://github.com/quickcmd/quickcmd/releases/latest/download/QuickCMD.exe";
        static string versionUrl = "https://raw.githubusercontent.com/quickcmd/quickcmd/main/version.txt";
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
            ch = GetStdHandle(STD_OUTPUT_HANDLE); Console.CursorVisible = false; Console.Title = "QuickCMD Hub v5.0";
            uint mode; if(GetConsoleMode(ch,out mode)) SetConsoleMode(ch,mode|ENABLE_VIRTUAL_TERMINAL_PROCESSING);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192); // TLS 1.2 + 1.1 + 1.0
            if (a.Length > 0 && a[0] == "/cmd") { LaunchPlainCMD(); return; }
            if (a.Length > 0 && a[0] == "/hack") { LoadConfigs(); ApplyTheme(themes[curTheme]); RunFakeScan(); return; }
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
                SetConsoleTextAttribute(ch, hi);
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 9);
                Console.Write("SYSTEME SECURISE - IDENTIFICATION REQUISE");
                Re();
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 10);
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("[C] Creer un compte  |  [ESC] Quitter");
                Re();
                string user = "", pass = "";
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 12);
                Console.Write("Utilisateur : ");
                Console.CursorVisible = true;
                user = Console.ReadLine();
                Console.CursorVisible = false;
                if(string.IsNullOrWhiteSpace(user)) { tentatives++; continue; }
                if(user.Trim().ToLower() == "c" && user.Trim().Length == 1) {
                    ShowCreateAccount(); LoadAccounts(); continue;
                }
                user = user.Trim();
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 13);
                Console.Write("Mot de passe : ");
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
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 15);
                Console.ForegroundColor = ConsoleColor.Red; Console.Write("ACCES REFUSE - TENTATIVE " + tentatives + "/3"); Re();
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 16);
                Console.ForegroundColor = ConsoleColor.DarkGray;
                string accts = "";
                foreach (string a in accounts) { string[] p = a.Split('|'); accts += (accts.Length>0?", ":"") + p[0]; }
                Console.Write("Comptes: " + accts); Re();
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
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 9);
            Console.Write("BIENVENUE - PREMIERE CONNEXION");
            Re();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 36) / 2), 11);
            Console.Write("Creez votre compte administrateur :");
            Re();
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 13);
            Console.Write("Utilisateur : ");
            Console.CursorVisible = true;
            string user = Console.ReadLine();
            if(string.IsNullOrWhiteSpace(user)) user = "admin";
            Console.CursorVisible = false;
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 14);
            Console.Write("Mot de passe : ");
            string pass = "";
            ConsoleKeyInfo k;
            while (true) {
                k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter && pass.Length > 0) break;
                if (k.Key == ConsoleKey.Escape) { Environment.Exit(0); }
                if (k.Key == ConsoleKey.Backspace && pass.Length > 0) { pass = pass.Substring(0, pass.Length - 1); Console.Write("\b \b"); }
                else if (k.Key != ConsoleKey.Backspace && k.KeyChar >= 32 && k.KeyChar <= 126) { pass += k.KeyChar; Console.Write("*"); }
            }
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 15);
            Console.Write("Confirmer : ");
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
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 17);
                Console.ForegroundColor = ConsoleColor.Red; Console.Write("Mots de passe differents. Utilisation de: " + pass); Re();
                Thread.Sleep(1500);
            }
            accounts = new string[] { user + "|" + pass + "|admin|" + DateTime.Now.ToString("yyyy-MM-dd") };
            SaveAccounts();
            loggedIn = true; loggedUser = user; loggedRole = "admin";
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - 30) / 2), 18);
            Console.ForegroundColor = ConsoleColor.Green; Console.Write("Compte administrateur cree !"); Re();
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
                @"                Hub v5.0                    "
            };
            ushort ac = ColorToAttr(themes[curTheme].A, ConsoleColor.Black);
            ushort n = ColorToAttr(themes[curTheme].F, ConsoleColor.Black);
            for (int i = 0; i < art.Length; i++) {
                SetConsoleTextAttribute(ch, i < 5 ? ac : n);
                Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - art[i].Length) / 2), 3 + i);
                Console.Write(art[i]); Thread.Sleep(60);
            }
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
                               "Extensions & Avance", "Themes", "A propos" };
            string[] userItems = { "Systeme & Gaming", "Reseau & Internet", "Fun / Cyber / Jeux", "Dev & Minecraft",
                               "IA / Assistant", "Cyberpunk", "Toolbox", "USB / Portable", "Reseau Fun", "Creatifs / Sims",
                               "Themes", "A propos" };
            string[] items = (loggedRole == "admin") ? adminItems : userItems;
            int sel = 0;
            while (true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("QUICKCMD HUB v5.0"+(loggedRole=="admin"?"":" [MODE INVITE]"));
                Console.WriteLine();
                for (int i = 0; i < items.Length; i++) {
                    Console.Write("     ");
                    if (i == sel) { Acc(); Console.Write(">> "); Hi(); Console.WriteLine(items[i]); Re(); }
                    else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.Write("   "+(i+1)+". "); Console.ForegroundColor=themes[curTheme].F; Console.WriteLine(items[i]); }
                }
                Console.WriteLine();
                Console.ForegroundColor=ConsoleColor.DarkGray;
                if(loggedRole=="admin") Console.WriteLine("     [H] Commandes cachees    [C] Comptes    [L] CMD    [Q] Quitter\n");
                else Console.WriteLine("     [L] CMD    [Q] Quitter\n");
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

        static void DrawTitle(string s) { Acc(); string l="=================================================="; Console.WriteLine(l); Hi(); Console.WriteLine(new string(' ',(l.Length-s.Length)/2)+s); Acc(); Console.WriteLine(l); Re(); }
        static void DrawSub(string s) { Acc(); Console.WriteLine("--- "+s+" ---"); Re(); Console.WriteLine(); }
        static void Any() { Console.ForegroundColor=ConsoleColor.DarkGray; Console.Write("Appuyez sur une touche..."); Console.ReadKey(true); }
        static void HandleMenu(int i) {
            if(loggedRole=="admin") {
                if(i==0)MenuSysGame(); else if(i==1)MenuNetwork(); else if(i==2)MenuSecurite(); else if(i==3)MenuFun();
                else if(i==4)MenuDevMC(); else if(i==5)MenuIA(); else if(i==6)MenuCyberpunk();
                else if(i==7)MenuToolbox(); else if(i==8)MenuUSB(); else if(i==9)MenuReseauFun();
                else if(i==10)MenuCreatif(); else if(i==11)MenuExtensions(); else if(i==12)MenuThemes(); else if(i==13)ShowAbout();
            } else {
                if(i==0)MenuSysGame(); else if(i==1)MenuNetwork(); else if(i==2)MenuFun();
                else if(i==3)MenuDevMC(); else if(i==4)MenuIA(); else if(i==5)MenuCyberpunk();
                else if(i==6)MenuToolbox(); else if(i==7)MenuUSB(); else if(i==8)MenuReseauFun();
                else if(i==9)MenuCreatif(); else if(i==10)MenuThemes(); else if(i==11)ShowAbout();
            }
        }

        static int MenuSelect(string title, string[] items) {
            int sel=0;
            while(true) {
                ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle(title);
                Console.WriteLine();
                for(int i=0;i<items.Length;i++) {
                    Console.Write("     ");
                    if(i==sel) { Acc(); Console.Write(">> "); Hi(); Console.Write(items[i]); Re(); }
                    else { Console.ForegroundColor=ConsoleColor.DarkGray; Console.Write("   "); Console.ForegroundColor=themes[curTheme].F; Console.Write(items[i]); }
                    Console.WriteLine();
                }
                Console.ForegroundColor=ConsoleColor.DarkGray;
                Console.WriteLine("\n     [Enter] choisir  [Escape] retour");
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
                "Outil DNS (flush, lookup, set)"};
            while(true) {
                int sel=MenuSelect("RESEAU & INTERNET", items);
                if(sel<0) return;
                if(sel==0)RunWifiInfo(); else if(sel==1)RunIPGeo(); else if(sel==2)RunSpeedtest();
                else if(sel==3)RunWifiScan(); else if(sel==4)RunMonitorConn(); else if(sel==5)RunDiagNet();
                else if(sel==6)RunPortScanner(); else if(sel==7)RunWifiPanel(); else if(sel==8)RunDeviceDetect();
                else if(sel==9)RunDNSTool();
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
            string[] bios={"QuickCMD BIOS v5.0 (C) 2026","","CPU: Intel(r) Core(tm) @ "+rng.Next(2,5)+"."+rng.Next(0,9)+"GHz","RAM: "+rng.Next(4,32)+" GB OK","","SATA: SSD 256GB","SATA: HDD 1TB","USB: Detected","","Initialisation...","","Press DEL to enter Setup","Press F12 for Boot Menu","Press ESC to skip...","","Starting Windows..."};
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
            string[] items = {"Lanceur VS Code + dossier","Menu Git (status/add/commit/push)","Generateur de projets (template)","Minecraft: Launcher Fabric/Forge","Minecraft: Auto backup serveur","Createur de fichiers","Installer outils dev (winget)"};
            while(true) {
                int sel=MenuSelect("DEV & MINECRAFT", items);
                if(sel<0) return;
                if(sel==0)RunVSLaunch(); else if(sel==1)RunGitMenu(); else if(sel==2)RunProjetGen();
                else if(sel==3)RunMinecraftMC(); else if(sel==4)RunMinecraftBackup(); else if(sel==5)RunFileCreator(); else if(sel==6)RunDevInstall();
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
        static void RunFileCreator(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("CREATEUR FICHIERS");
            Console.Write("Chemin complet : ");string p=Console.ReadLine();if(string.IsNullOrWhiteSpace(p))return;
            try{File.WriteAllText(p,"");Console.WriteLine("Fichier cree : "+p);}catch(Exception ex){Console.WriteLine("Erreur: "+ex.Message);}Any();
        }
        static void RunDevInstall(){ApplyTheme(themes[curTheme]);Console.Clear();DrawTitle("INSTALL OUTILS DEV");
            string[] pkgs={"Microsoft.VisualStudioCode","Git.Git","OpenJS.NodeJS","Microsoft.WindowsSDK","Microsoft.DotNet.SDK.8"};
            Console.WriteLine("Installation des outils de developpement :\n");foreach(string p in pkgs){Console.Write("  "+p+" ... ");
                try{Process pw=Process.Start(new ProcessStartInfo{FileName="winget",Arguments="install -e --id "+p+" --accept-package-agreements --accept-source-agreements",UseShellExecute=true,WindowStyle=ProcessWindowStyle.Normal});if(pw!=null)pw.WaitForExit(60000);Console.ForegroundColor=ConsoleColor.Green;Console.WriteLine("OK");Re();}catch{Console.ForegroundColor=ConsoleColor.Red;Console.WriteLine("ERREUR");Re();}}Any();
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
            Console.WriteLine("  QuickCMD Hub v5.0\n  Terminal multifonction Windows\n  C# (.NET 4.x)\n\n  80+ outils integres\n  8 themes\n  Systeme de login\n  IA / Assistant\n  Cyberpunk / Futuriste\n  Toolbox / Multi-outils\n  USB / Portable\n  Reseau Fun\n  Creatifs / Simulations\n  Commandes cachees\n  Animations\n\n  Commandes cachees: H au menu\n");Any();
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
            string[] items = {"Chatbot IA (questions tech)","Generateur de commandes","Lanceur intelligent d'apps","Assistant contexte tech","Chat Ollama (IA locale)","Configurer Ollama"};
            while(true) {
                int sel=MenuSelect("IA / ASSISTANT", items);
                if(sel<0) return;
                if(sel==0)RunChatbot(); else if(sel==1)RunCmdGenerator(); else if(sel==2)RunSmartLauncher(); else if(sel==3)RunTechAssistant();
                else if(sel==4)RunOllamaChat(); else if(sel==5)RunOllamaConfig();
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
                else if(q.Contains("qui")&&q.Contains("tu"))rep="Je suis QuickBot, assistant IA integre a QuickCMD Hub v5.0.";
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
            Console.WriteLine("  Connexion a Ollama sur " + ollamaHost + "\n");
            try {
                WebClient wc2 = new WebClient(); wc2.Encoding = Encoding.UTF8; wc2.Headers.Add("Content-Type", "application/json");
                string pingResp = wc2.DownloadString(ollamaHost);
            } catch {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("  Ollama inaccessible sur " + ollamaHost);
                Console.WriteLine("  Verifiez qu'Ollama tourne : ollama serve");
                Console.WriteLine("  Utilisez [6] Configurer Ollama pour changer l'hote/modele");
                Re(); Any(); return;
            }
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  Connecte a Ollama ! Modele: " + ollamaModel);
            Re();
            Console.WriteLine("  Tapez 'exit' pour quitter, '/model' pour changer de modele\n");
            while(true) {
                Console.ForegroundColor = ConsoleColor.Cyan; Console.Write("  Vous> "); Re();
                string input = Console.ReadLine();
                if(input == null || input.ToLower() == "exit") break;
                if(input.ToLower() == "/model") {
                    Console.Write("  Nouveau modele (ex: llama3.2, mistral, gemma2): "); string m = Console.ReadLine();
                    if(!string.IsNullOrWhiteSpace(m)) { ollamaModel = m.Trim(); Console.WriteLine("  Modele change pour: " + ollamaModel); }
                    continue;
                }
                Console.Write("  " + ollamaModel); for(int j=0;j<3;j++) { Thread.Sleep(300); Console.Write("."); } Console.WriteLine();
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
                        Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("  " + answer); Re();
                    } else {
                        int errIdx = resp.IndexOf("\"error\":\"");
                        if(errIdx >= 0) {
                            errIdx += 9; int eEnd = resp.IndexOf("\"", errIdx);
                            string err = resp.Substring(errIdx, eEnd - errIdx);
                            Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Erreur: " + err); Re();
                        } else {
                            Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Erreur: reponse inattendue"); Re();
                        }
                    }
                } catch(Exception ex) {
                    Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("  Erreur Ollama: " + ex.Message); Re();
                }
                Console.WriteLine();
            }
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

        static void RunOllamaConfig() {
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("CONFIGURATION OLLAMA");
            Console.WriteLine("  Configuration actuelle:\n");
            Console.WriteLine("  Hote:   " + ollamaHost);
            Console.WriteLine("  Modele: " + ollamaModel + "\n");
            Console.WriteLine("  [1] Changer l'hote (ex: http://192.168.1.42:11434)");
            Console.WriteLine("  [2] Changer le modele (ex: llama3.2, mistral, gemma2, deepseek-coder)");
            Console.WriteLine("  [3] Tester la connexion");
            Console.WriteLine("  [0] Retour\n");
            char c = Console.ReadKey(true).KeyChar;
            if(c == '1') {
                Console.Write("  Nouvel hote: "); string h = Console.ReadLine();
                if(!string.IsNullOrWhiteSpace(h)) { ollamaHost = h.Trim().TrimEnd('/'); Console.WriteLine("  Hote mis a jour."); }
            } else if(c == '2') {
                Console.Write("  Nouveau modele: "); string m = Console.ReadLine();
                if(!string.IsNullOrWhiteSpace(m)) { ollamaModel = m.Trim(); Console.WriteLine("  Modele mis a jour."); }
            } else if(c == '3') {
                Console.Write("  Test de connexion a " + ollamaHost + "...");
                try { WebClient wc = new WebClient(); wc.Encoding = Encoding.UTF8; string r = wc.DownloadString(ollamaHost);
                    Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine(" OK !"); Re();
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
                        Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine("  Reponse: " + ans); Re();
                    }
                } catch(Exception ex) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine(" ECHEC: " + ex.Message); Re(); }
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
            string[] items = {"Boite a outils dev","Hub de scripts","Gestionnaire serveur","Dashboard PC (temps reel)","Convertisseur unites","Calculatrice rapide"};
            while(true) {
                int sel=MenuSelect("TOOLBOX / MULTI-OUTILS", items);
                if(sel<0) return;
                if(sel==0)RunDevTools(); else if(sel==1)RunScriptHub(); else if(sel==2)RunServerManager(); else if(sel==3)RunDashboard(); else if(sel==4)RunUnitConv(); else if(sel==5)RunCalc();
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
            string[] items = {"API HTTP locale (serveur local)","Systeme de plugins (.dll/.bat/.ps1)","Discord RPC + Webhook","Systeme de logs","Mises a jour automatiques","Creer lanceur Win+R (hack)"};
            while(true) {
                int sel=MenuSelect("EXTENSIONS & AVANCE", items);
                if(sel<0) return;
                if(sel==0) RunLocalAPI(); else if(sel==1) RunPluginSystem(); else if(sel==2) RunDiscordRPC(); else if(sel==3) RunLogSystem(); else if(sel==4) RunAutoUpdate(); else if(sel==5) RunCreateLauncher();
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
                        data="{\"status\":\"ok\",\"version\":\""+currentVersion+"\",\"uptime\":\""+DateTime.Now.ToString("HH:mm:ss")+"\"}";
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
                        data="<html><body><h1>QuickCMD API</h1><p>Endpoints: /status, /execute?cmd=..., /theme?id=...</p></body></html>";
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
            ApplyTheme(themes[curTheme]); Console.Clear(); DrawTitle("LANCEUR WIN+R - HACK");
            Console.WriteLine("  Cree un lanceur pour le FAUX SCAN\n  accessible depuis Exeuter (Win+R).\n");
            string batPath=appDir+"\\quickcmd_hack.bat";
            string exePath=System.Reflection.Assembly.GetExecutingAssembly().Location;
            try {
                if(!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                File.WriteAllText(batPath, "@echo off\r\nstart \"\" \""+exePath+"\" /hack\r\n");
                Console.ForegroundColor=ConsoleColor.Green;
                Console.WriteLine("  Fichier cree :");
                Console.WriteLine("  "+batPath);
                Re();
                Console.WriteLine("\n  Pour utiliser :");
                Console.WriteLine("  1. Choisissez [1] pour ajouter au PATH");
                Console.WriteLine("  2. Win+R, tapez :  quickcmd_hack");
                Console.WriteLine("  3. Le FAUX HACK se lance directement !\n");
                Console.WriteLine("  [1] Ajouter au PATH utilisateur (aucun admin requis)");
                Console.WriteLine("  [0] Retour\n");
                char c=Console.ReadKey(true).KeyChar;
                if(c=='1') {
                    try {
                        string userPath=Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User)??"";
                        if(userPath.Length>0 && !userPath.EndsWith(";")) userPath+=";";
                        if(!userPath.Contains(appDir)) {
                            Environment.SetEnvironmentVariable("Path", userPath+appDir, EnvironmentVariableTarget.User);
                            string currentPath=Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Process)??"";
                            Environment.SetEnvironmentVariable("Path", currentPath+";"+appDir, EnvironmentVariableTarget.Process);
                            Console.ForegroundColor=ConsoleColor.Green;
                            Console.WriteLine("  Repertoire ajoute au PATH utilisateur !");
                            Console.WriteLine("  Vous pouvez maintenant taper 'quickcmd_hack' dans Win+R.");
                            Re();
                        } else {
                            Console.WriteLine("  Deja dans le PATH.");
                        }
                    } catch(Exception ex) { Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("  Erreur PATH: "+ex.Message); Re(); }
                }
            } catch(Exception ex) { Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine("  Erreur: "+ex.Message); Re(); }
            Any();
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
    }
}
