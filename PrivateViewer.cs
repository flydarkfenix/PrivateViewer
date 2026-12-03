using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// ==============================================================================
// METADATI UFFICIALI E FIRMA INDELEBILE DELL'AUTORE (Proprietà file .EXE Windows)
// ==============================================================================
[assembly: AssemblyTitle("PrivateViewer (Stealth & School Edition)")]
[assembly: AssemblyDescription("Created by Alex Ponzin (@Ilponz) - Anti-Capture Multi-Tab Protected Workspace with AdBlock, DarkMode & Click-Through")]
[assembly: AssemblyCompany("Alex Ponzin (Ilponz)")]
[assembly: AssemblyProduct("PrivateViewer")]
[assembly: AssemblyCopyright("Copyright © 2026 Alex Ponzin (@Ilponz). All rights reserved.")]
[assembly: AssemblyTrademark("Original Software by Alex Ponzin")]
[assembly: AssemblyVersion("2.7.0.0")]
[assembly: AssemblyFileVersion("2.7.0.0")]

namespace PrivateViewerApp
{
    public class MainForm : Form, IMessageFilter
    {
        // Costanti autore
        public const string AUTHOR_NAME = "Alex Ponzin";
        public const string AUTHOR_HANDLE = "@Ilponz";
        public const string REPO_URL = "https://github.com/flydarkfenix/PrivateViewer";

        // Win32 API Constants & Functions
        private const uint WDA_NONE = 0x00000000;
        private const uint WDA_MONITOR = 0x00000001;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSCOMMAND = 0x0112;
        private const int SC_MINIMIZE = 0xF020;
        private const int SC_CLOSE = 0xF060;

        private const int SW_HIDE = 0;
        private const int SW_SHOWNORMAL = 1;
        private const int SW_SHOW = 5;
        private const int SW_RESTORE = 9;

        // Window Styles per Click-Through (trasparenza completa al cursore del mouse)
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;

        // Global Hotkeys Win32 senza alcun conflitto con Windows (combinazioni sicure Ctrl+Alt)
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;

        private const int HOTKEY_CLICKTHROUGH = 9001; // Ctrl + Alt + X
        private const int HOTKEY_PANIC        = 9002; // Ctrl + Alt + Q
        private const int HOTKEY_OPACITY_ZERO = 9003; // Ctrl + Alt + 0 (Opacità 0% istantanea)
        private const int HOTKEY_OPACITY_FULL = 9004; // Ctrl + Alt + 9 (Ripristino opacità 100%)
        private const int HOTKEY_TOGGLE_SHOW  = 9005; // Ctrl + Alt + P (Mostra/Nascondi rapido)

        // Guida predefinita alle scorciatoie e alle funzioni di PrivateViewer
        private const string DEFAULT_NOTES_CONTENT = 
            "// =============================================================================\r\n" +
            "// 🛡️ PrivateViewer - GUIDA RAPIDA & SCORCIATOIE DA TASTIERA\r\n" +
            "// Ideato e creato da: Alex Ponzin (@Ilponz)\r\n" +
            "// Repository: " + REPO_URL + "\r\n" +
            "// =============================================================================\r\n" +
            "//\r\n" +
            "// 🚨 EMERGENZA & PRIVACY:\r\n" +
            "//   • Ctrl + Alt + Q    : PANIC EXIT (Chiusura istantanea a zero tracce e pulizia RAM/cache)\r\n" +
            "//   • Ctrl + Alt + P    : Mostra / Nascondi finestra rapido da qualsiasi applicazione\r\n" +
            "//   • ESC               : BOSS KEY (Nasconde all'istante l'applicazione nella tray)\r\n" +
            "//   • 👻 Stealth        : Finestra invisibile nella barra delle applicazioni di Windows\r\n" +
            "//   • 🛡️ Anti-Cattura   : Schermo nero protetto contro screenshot, OBS, Teams e software spia\r\n" +
            "//\r\n" +
            "// 👁️ TRASPARENZA & VISIBILITÀ (0% - 100%):\r\n" +
            "//   • Ctrl + Alt + 0    : Opacità 0% (Completamente invisibile ma attiva e trasparente)\r\n" +
            "//   • Ctrl + Alt + 9    : Opacità 100% (Ripristino visibilità piena della finestra)\r\n" +
            "//   • Ctrl + ↑ / ↓ (+/-): Aumenta o diminuisce l'opacità del 5%\r\n" +
            "//   • Slider Opacità    : Regolazione fluida continua da 0% a 100%\r\n" +
            "//\r\n" +
            "// 🖱️ INTERAZIONE & CLIC-ATTRAVERSO:\r\n" +
            "//   • Ctrl + Alt + X    : Clic-Attraverso On/Off (i clic passano attraverso alle app sotto)\r\n" +
            "//\r\n" +
            "// 🖥️ NAVIGAZIONE & SCHERMO:\r\n" +
            "//   • Ctrl + Shift + D  : Dark Mode forzata universale su tutte le pagine web\r\n" +
            "//   • Ctrl + M (o F1)   : Nascondi / Mostra la barra comandi superiore (Zen Mode)\r\n" +
            "//   • Ctrl + Shift + M  : Finestra minuscola / compatta (Picture-in-Picture)\r\n" +
            "//   • F11               : Schermo Intero On/Off\r\n" +
            "//\r\n" +
            "// 📑 GESTIONE SCHEDE, NOTE PRECARICATE & FILE INTERNI:\r\n" +
            "//   • Ctrl + T          : Nuova scheda web protetta\r\n" +
            "//   • Ctrl + W          : Chiudi la scheda corrente\r\n" +
            "//   • Ctrl + Tab        : Passa alla scheda successiva\r\n" +
            "//   • Ctrl + Shift + Tab: Passa alla scheda precedente\r\n" +
            "//   • Ctrl + O          : Apri File/PDF tramite Browser Interno Protetto\r\n" +
            "//   • Ctrl + A / Ctrl+F : Seleziona tutto / Cerca parola chiave nelle Note\r\n" +
            "//   • 📥 Precarica Note : Carica file .txt/.md in RAM (niente Esplora Risorse)\r\n" +
            "//   • Cartella Note\\    : Se presente accanto all'.exe, precarica i .txt/.md all'avvio\r\n" +
            "//   • Tasto Centrale    : Fai clic con la rotellina su una scheda per chiuderla\r\n" +
            "//   • Trascina Schede   : Sposta e riordina le linguette a piacimento\r\n" +
            "//   • Tasto [+]         : Apri una nuova scheda a destra\r\n" +
            "//   • Doppio Clic Barra : Crea una nuova scheda su uno spazio vuoto\r\n" +
            "//   • Tasto Destro      : Menu contestuale (Duplica, Chiudi altre, Ricarica)\r\n" +
            "//   • Drag & Drop File  : Trascina PDF/immagini (Browser) o .txt/.md (Note in RAM)\r\n" +
            "//\r\n" +
            "// =============================================================================\r\n" +
            "// 📝 NOTE PERSONALI (Scrivi qui sotto i tuoi appunti - protetti da screenshot):\r\n" +
            "// =============================================================================\r\n\r\n";

        // Contenuto incorporato della guida completa VeraCrypt (in RAM, zero file .txt su disco)
        private const string EMBEDDED_APPUNTI_TITLE = "📄 Appunti VeraCrypt";
        private const string EMBEDDED_APPUNTI_CONTENT =
            "===============================================================================\r\n" +
            "  GUIDA COMPLETA VERACRYPT \u2013 ESERCIZIO verifica.hc + CASI SIMILI & EVENIENZE\r\n" +
            "  (Usa Ctrl+F in questa scheda per cercare subito parole chiave!)\r\n" +
            "===============================================================================\r\n\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "1) TRACCIA DELL'ESERCIZIO PRINCIPALE (verifica.hc)\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "- Volume Standard: verifica.hc | Twofish + Streebog | 10 MB | Password 10 char\r\n" +
            "  (maiuscole, minuscole, numeri, simboli) | FS: NTFS | Dentro: immagine cavallo.\r\n" +
            "- Volume Nascosto (dentro verifica.hc): Camellia + SHA-512 | 2 MB | Password\r\n" +
            "  21 char (maiuscole, minuscole, numeri, simboli) | FS: exFAT | Dentro: albero.\r\n" +
            "- Consegna: verifica.hc + password.txt (con entrambe le password).\r\n\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "2) PROCEDURA ESATTA PASSO-PASSO (verifica.hc)\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "[FASE A] CREAZIONE VOLUME STANDARD (ESTERNO)\r\n" +
            "1. Apri VeraCrypt \u2192 clicca 'Create Volume' (Crea un volume).\r\n" +
            "2. Scegli 'Create an encrypted file container' (Crea file contenitore criptato).\r\n" +
            "3. Scegli 'Standard VeraCrypt volume' (Volume VeraCrypt standard) \u2192 Avanti.\r\n" +
            "4. 'Select File...' (Seleziona file) \u2192 scegli la cartella e scrivi: verifica.hc\r\n" +
            "5. Encryption Options (Opzioni cifratura):\r\n" +
            "   - Encryption Algorithm: Twofish\r\n" +
            "   - Hash Algorithm: Streebog\r\n" +
            "6. Volume Size (Dimensione): scrivi 10 e seleziona MB \u2192 Avanti.\r\n" +
            "7. Volume Password (10 caratteri esatti con Ma+mi+num+simb):\r\n" +
            "   - Esempio pronto (10 char): Cavallo#7Q\r\n" +
            "   - (Se esce l'avviso '< 20 caratteri', clicca 'Yes / S\u00EC' per continuare).\r\n" +
            "8. Volume Format (Formattazione):\r\n" +
            "   - Filesystem: NTFS  |  Cluster: Default\r\n" +
            "   - Muovi il mouse a caso nella finestra finch\u00E9 la barra diventa verde \u2192 Format.\r\n" +
            "   - Alla fine clicca OK poi Exit (Esci).\r\n\r\n" +
            "[FASE B] INSERIMENTO IMMAGINE DEL CAVALLO NEL VOLUME ESTERNO\r\n" +
            "1. Nella finestra principale VeraCrypt seleziona una lettera libera (es. M:).\r\n" +
            "2. 'Select File...' \u2192 scegli verifica.hc \u2192 clicca 'Mount' (Monta).\r\n" +
            "3. Inserisci la password esterna: Cavallo#7Q \u2192 OK.\r\n" +
            "4. Apri il disco M: in Esplora Risorse e copia dentro un'immagine LEGGERA di\r\n" +
            "   un cavallo (es. .jpg/.png piccola, possibilmente < 1 MB per non togliere\r\n" +
            "   troppo spazio al volume nascosto).\r\n" +
            "5. FONDAMENTALE: torna in VeraCrypt e clicca 'Dismount' (Smonta) su M:!\r\n\r\n" +
            "[FASE C] CREAZIONE VOLUME NASCOSTO DENTRO verifica.hc (DIRECT MODE)\r\n" +
            "1. Clicca 'Create Volume' \u2192 'Create an encrypted file container'.\r\n" +
            "2. Scegli 'Hidden VeraCrypt volume' (Volume VeraCrypt nascosto) \u2192 Avanti.\r\n" +
            "3. Scegli 'Direct mode' (Modalit\u00E0 diretta) perch\u00E9 verifica.hc esiste gi\u00E0!\r\n" +
            "4. 'Select File...' \u2192 seleziona verifica.hc \u2192 Avanti.\r\n" +
            "5. Inserisci la password del volume ESTERNO (Cavallo#7Q) \u2192 Avanti.\r\n" +
            "6. Hidden Volume Encryption Options:\r\n" +
            "   - Encryption Algorithm: Camellia (scritto 'Camelia' nella traccia)\r\n" +
            "   - Hash Algorithm: SHA-512\r\n" +
            "7. Hidden Volume Size: VeraCrypt calcola il massimo spazio libero rimasto\r\n" +
            "   (con NTFS esterno sar\u00E0 circa ~4-5 MB su 10 MB) \u2192 scrivi 2 e scegli MB.\r\n" +
            "8. Hidden Volume Password (21 caratteri esatti, DIVERSA da quella esterna!):\r\n" +
            "   - Esempio pronto (21 char): Albero!Verde#2026Qx9@\r\n" +
            "9. Hidden Volume Format:\r\n" +
            "   - Filesystem: exFAT  |  Cluster: Default\r\n" +
            "   - Muovi il mouse per l'entropia \u2192 Format \u2192 OK \u2192 Exit.\r\n\r\n" +
            "[FASE D] INSERIMENTO IMMAGINE DELL'ALBERO NEL VOLUME NASCOSTO\r\n" +
            "1. Seleziona una lettera (es. M:) \u2192 verifica.hc \u2192 'Mount' (Monta).\r\n" +
            "2. Inserisci la password NASCOSTA (Albero!Verde#2026Qx9@) \u2192 OK.\r\n" +
            "   (VeraCrypt riconosce automaticamente quale volume aprire dalla password!)\r\n" +
            "3. Apri M: e copia dentro un'immagine LEGGERA di un albero (< 1 MB).\r\n" +
            "4. Torna in VeraCrypt e clicca 'Dismount' (Smonta)!\r\n\r\n" +
            "[FASE E] CREAZIONE password.txt & VERIFICA CONSEGNA\r\n" +
            "1. Controlla che verifica.hc sia completamente SMONTATO (altrimenti il file\r\n" +
            "   risulta bloccato o incompleto durante la copia/consegna!).\r\n" +
            "2. Crea password.txt (blocco note) con testo chiaro, es.:\r\n" +
            "   VOLUME STANDARD (ESTERNO): Cavallo#7Q\r\n" +
            "   VOLUME NASCOSTO (HIDDEN): Albero!Verde#2026Qx9@\r\n" +
            "3. Test finale rapido (30 secondi):\r\n" +
            "   - Monta con Cavallo#7Q \u2192 vedi l'immagine del cavallo \u2192 Dismount.\r\n" +
            "   - Monta con Albero!Verde#2026Qx9@ \u2192 vedi l'immagine dell'albero \u2192 Dismount.\r\n" +
            "4. Verifica che il file si chiami esattamente verifica.hc (non verifica.hc.txt).\r\n\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "3) ERRORI POSSIBILI & TRUCCHI DA SAPERE (COSA FARE SE...)\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "- ERRORE NTFS / exFAT SU VOLUMI PICCOLI (2 MB o 10 MB):\r\n" +
            "  Per NTFS e exFAT, VeraCrypt usa il formattatore di Windows (FormatEx).\r\n" +
            "  Se la dimensione \u00E8 sotto il minimo richiesto da Windows, esce l'avviso:\r\n" +
            "  'Windows failed to format the volume as NTFS/exFAT... Format as FAT instead?'\r\n" +
            "  Cosa fare:\r\n" +
            "  1) Assicurati di aver lasciato Cluster = 'Default' (non forzare cluster enormi).\r\n" +
            "  2) Se su quel PC Windows rifiuta exFAT a 2 MB (o NTFS a 10 MB): segnala la cosa\r\n" +
            "     al docente se possibile, oppure verifica se con Cluster piccoli / FAT\r\n" +
            "     di fallback il formato si completa (in exFAT/NTFS i cluster e i metadati\r\n" +
            "     richiedono uno spazio minimo che dipende anche dalla versione di Windows).\r\n\r\n" +
            "- PERCH\u00C9 NTFS SUL VOLUME ESTERNO RIDUCE LA DIMENSIONE DEL NASCOSTO:\r\n" +
            "  NTFS scrive la MFT (Master File Table) circa a MET\u00C0 del volume. Poich\u00E9 il\r\n" +
            "  volume nascosto pu\u00F2 stare solo nello spazio libero DOPO la MFT, un volume\r\n" +
            "  esterno NTFS limita il nascosto a meno di ~50% della dimensione totale.\r\n" +
            "  (Es. su 10 MB NTFS il nascosto di 2 MB ci sta; un nascosto da 7 MB no!)\r\n" +
            "  Se in un altro esercizio puoi scegliere tu il FS esterno per fare un\r\n" +
            "  nascosto grande (80-90%), usa FAT o exFAT per l'esterno.\r\n\r\n" +
            "- REGOLA D'ORO SE DEVI RIAPRIRE L'ESTERNO DOPO AVER CREATO IL NASCOSTO:\r\n" +
            "  Se monti il volume ESTERNO normalmente e ci scrivi nuovi file sopra,\r\n" +
            "  Windows non sa che esiste il volume nascosto e RISCHIA DI SOVRASCRIVERLO!\r\n" +
            "  Per scrivere sull'esterno in sicurezza:\r\n" +
            "  \u2192 Finestra password \u2192 'Mount Options...' (Opzioni di montaggio)\r\n" +
            "  \u2192 Spunta 'Protect hidden volume against damage caused by writing to outer\r\n" +
            "    volume' (Proteggi volume nascosto da danni...)\r\n" +
            "  \u2192 Inserisci l\u00EC la password del volume NASCOSTO (mentre nel campo principale\r\n" +
            "    metti la password del volume ESTERNO).\r\n" +
            "  \u2192 In alternativa, se devi solo leggere l'esterno: spunta 'Mount volume as\r\n" +
            "    read-only' (Monta in sola lettura).\r\n\r\n" +
            "- NORMAL MODE vs DIRECT MODE (Volume Nascosto):\r\n" +
            "  \u2022 Normal mode: crea DA ZERO sia il volume esterno sia il nascosto in un\r\n" +
            "    unico wizard guidato (usalo se NON hai gi\u00E0 creato il contenitore esterno).\r\n" +
            "  \u2022 Direct mode: aggiunge il volume nascosto dentro un contenitore standard\r\n" +
            "    che hai GI\u00C0 creato e popolato prima (come nell'esercizio verifica.hc).\r\n\r\n" +
            "- CONTROLLO LUNGHEZZA PASSWORD & TASTIERA:\r\n" +
            "  \u2022 Conta bene i caratteri: 10 caratteri esatti / 21 caratteri esatti.\r\n" +
            "  \u2022 Spunta 'Display password' (Mostra password) solo se sei sicuro che nessuno\r\n" +
            "    guarda, oppure scrivi la password prima in un txt/Note protette e incolla\r\n" +
            "    (senza spazi finali!) cos\u00EC non rischi errori per tastiera IT/US o CapsLock.\r\n" +
            "  \u2022 Password di riserva pronte (tutte con Ma + mi + numeri + simboli):\r\n" +
            "    - 8 char  : Bosco27!          (1M,4m,2n,1s = 8)\r\n" +
            "    - 10 char : Cavallo#7Q        (2M,6m,1n,1s -> 10)\r\n" +
            "    - 10 char : Tigre!84kM        (2M,5m,2n,1s -> 10)\r\n" +
            "    - 12 char : R7!vQ2#nL9@x      (3M,3m,3n,3s -> 12)\r\n" +
            "    - 16 char : Sole!92Luna#Qx4@  (3M,7m,3n,3s -> 16)\r\n" +
            "    - 21 char : Albero!Verde#2026Qx9@ (3M,10m,5n,3s -> 21)\r\n" +
            "    - 21 char : Monte!Fiume#9482Zk7@W (4M,9m,5n,3s -> 21)\r\n\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "4) VARIANTI FREQUENTI IN ALTRI ESERCIZI VERACRYPT\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "- CONTENITORE FILE vs PARTIZIONE / CHIAVETTA USB:\r\n" +
            "  \u2022 File container (.hc): crea un singolo file portatile (non tocca i dischi).\r\n" +
            "  \u2022 Non-system partition/drive: cifra un'intera chiavetta USB o partizione\r\n" +
            "    ('Create encrypted volume and format it' cancella i dati; 'Encrypt\r\n" +
            "    partition in place' mantiene i dati esistenti ma richiede pi\u00F9 tempo).\r\n" +
            "    Controlla SEMPRE lettera e dimensione in GB prima di confermare!\r\n\r\n" +
            "- SCELTA FILESYSTEM (FAT vs exFAT vs NTFS):\r\n" +
            "  \u2022 FAT / FAT32: compatibile ovunque (Win/Mac/Linux), ottimo per volumi\r\n" +
            "    piccoli, ma NON supporta singoli file pi\u00F9 grandi di 4 GB.\r\n" +
            "  \u2022 exFAT: compatibile Win/Mac/Linux, supporta file > 4 GB, ottimo per USB.\r\n" +
            "  \u2022 NTFS: completo su Windows (permessi, file > 4 GB), sola lettura su Mac.\r\n\r\n" +
            "- ALGORITMI DI CIFRATURA & CASCATE:\r\n" +
            "  \u2022 Singoli: AES (pi\u00F9 veloce grazie ad AES-NI), Twofish, Serpent, Camellia,\r\n" +
            "    Kuznyechik.\r\n" +
            "  \u2022 A cascata (multipli): AES(Twofish), Twofish(Serpent),\r\n" +
            "    AES(Twofish(Serpent)), Camellia(Serpent), ecc. (pi\u00F9 lenti ma multi-cifra).\r\n" +
            "  \u2022 Hash: SHA-512, SHA-256, Whirlpool, Streebog, BLAKE2s-256.\r\n\r\n" +
            "- PIM (Personal Iterations Multiplier) & KEYFILES (File Chiave):\r\n" +
            "  \u2022 PIM: se l'esercizio lo chiede, spunta 'Use PIM' e inserisci il numero\r\n" +
            "    sia in creazione sia al Mount (altrimenti non monta!). Se lasciato vuoto\r\n" +
            "    usa il PIM standard di VeraCrypt.\r\n" +
            "  \u2022 Keyfiles: spunta 'Use keyfiles' \u2192 'Keyfiles...' \u2192 aggiungi il file (o\r\n" +
            "    generane uno con 'Generate Random Keyfile'). NON modificare o rinominare\r\n" +
            "    il keyfile (o cambiarne il contenuto), e consegnalo se richiesto!\r\n\r\n" +
            "- MENU UTILI EXTRA:\r\n" +
            "  \u2022 Cambiare password/PIM/keyfile: Volumes \u2192 Change Volume Password...\r\n" +
            "  \u2022 Backup header (salva copia intestazione): Tools \u2192 Backup Volume Header\r\n" +
            "  \u2022 Ripristino header danneggiato: Tools \u2192 Restore Volume Header\r\n" +
            "  \u2022 Decifrare partizione/USB: Volumes \u2192 Permanently Decrypt\r\n" +
            "  \u2022 Test velocit\u00E0 CPU sugli algoritmi: Tools \u2192 Benchmark...\r\n\r\n" +
            "- CHECKLIST RAPIDA PRIMA DI CONSEGNARE:\r\n" +
            "  [1] Nome file esatto (es. verifica.hc, estensione reale visibile).\r\n" +
            "  [2] Algoritmi cifratura + hash esatti (es. Twofish+Streebog / Camellia+SHA-512).\r\n" +
            "  [3] Dimensioni e FS esatti (es. 10 MB NTFS / 2 MB exFAT).\r\n" +
            "  [4] File giusti dentro il volume giusto (cavallo nell'esterno, albero nel nascosto).\r\n" +
            "  [5] Dismount eseguito su tutte le unit\u00E0 prima di copiare/consegnare.\r\n" +
            "  [6] password.txt salvato con entrambe le password (pi\u00F9 eventuale PIM/keyfile).\r\n\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "5) RIFERIMENTO RAPIDO ESERCIZIO 1 (5 MB FAT / 3 MB FAT)\r\n" +
            "-------------------------------------------------------------------------------\r\n" +
            "- File: esercizio1.hc\r\n" +
            "- Esterno : Twofish | 5 MB | FAT | Pass (8 char): Bosco27!      | File: cespuglio\r\n" +
            "- Nascosto: AES     | 3 MB | FAT | Pass (12 char): R7!vQ2#nL9@x | File: albero\r\n";

        // DWM Attributes per Dark Title Bar nativo Windows
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowDisplayAffinity(IntPtr hWnd, out uint pdwAffinity);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCapture(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private static int GetWindowExStyle(IntPtr hWnd)
        {
            if (IntPtr.Size == 8)
                return unchecked((int)GetWindowLongPtr64(hWnd, GWL_EXSTYLE).ToInt64());
            else
                return GetWindowLong32(hWnd, GWL_EXSTYLE);
        }

        private static void SetWindowExStyle(IntPtr hWnd, int newExStyle)
        {
            if (IntPtr.Size == 8)
                SetWindowLongPtr64(hWnd, GWL_EXSTYLE, new IntPtr(newExStyle));
            else
                SetWindowLong32(hWnd, GWL_EXSTYLE, newExStyle);
        }

        // Domini e percorsi per Blocco Ad & Tracker integrato
        private static readonly string[] AdTrackerDomains = new string[] {
            "doubleclick.net",
            "googlesyndication.com",
            "adservice.google.com",
            "google-analytics.com",
            "googletagmanager.com",
            "criteo.com",
            "criteo.net",
            "outbrain.com",
            "taboola.com",
            "adnxs.com",
            "amazon-adsystem.com",
            "scorecardresearch.com",
            "quantserve.com",
            "adroll.com",
            "popads.net",
            "propellerads.com",
            "moatads.com",
            "smartadserver.com",
            "pubmatic.com",
            "openx.net",
            "rubiconproject.com",
            "zedo.com",
            "serving-sys.com",
            "adcolony.com",
            "flashtalking.com",
            "yieldmo.com",
            "casalemedia.com",
            "indexexchange.com",
            "applovin.com",
            "vungle.com",
            "unityads.unity3d.com",
            "chartboost.com",
            "advertising.com",
            "hotjar.com",
            "clarity.ms",
            "yandex.ru/metrika",
            "mc.yandex.ru"
        };

        private static bool IsAdOrTrackerUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string lower = url.ToLowerInvariant();
            for (int i = 0; i < AdTrackerDomains.Length; i++)
            {
                if (lower.Contains(AdTrackerDomains[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static uint WM_SHOW_FIRST_INSTANCE;
        private static System.Threading.Mutex singleMutex;

        // Core WebView2 Shared Environment & Concurrency Controls
        private static CoreWebView2Environment sharedEnv;
        private static Task<CoreWebView2Environment> envInitTask;
        private static readonly object envLock = new object();
        private static readonly System.Threading.SemaphoreSlim wvInitSemaphore = new System.Threading.SemaphoreSlim(1, 1);
        private bool isAddingTab = false;
        private static string activeSessionFolder;

        // Top Control Panel (Unico, pulito e compatto)
        private Panel topPanel;
        private FlowLayoutPanel flowTopLeft;
        private Label lblTitle;
        private Button btnToggleAffinity;
        private Button btnOpenFile;
        private Button btnClickThrough;
        private bool isClickThrough = false;
        private Button btnDarkMode;
        private bool isForcedDark = true;
        private Button btnPanic;
        private Button btnToggleMenu;
        private Button btnMiniMode;
        private CheckBox chkAlwaysOnTop;
        private CheckBox chkHideTaskbar;
        private Panel pnlOpacity;
        private TrackBar tbOpacity;
        private Label lblOpacity;

        // Mini Mode State & Slider
        private bool isMiniMode = false;
        private Size prevNormalSize = new Size(1040, 700);
        private Point prevNormalLocation;
        private Panel pnlMiniSize;
        private TrackBar tbMiniSize;
        private Label lblMiniSize;

        // Mini bar visibile quando la barra superiore è nascosta
        private Panel pnlMiniBar;
        private Button btnRestoreMenu;
        private Label lblMiniShortcuts;
        private bool isMenuHidden = false;

        // FullScreen State
        private bool isFullScreen = false;
        private FormWindowState prevWindowState;
        private FormBorderStyle prevBorderStyle;

        // Bottom Watermark Panel (Indelebile & Responsive)
        private Panel bottomPanel;
        private Label lblFooterStatus;
        private LinkLabel lnkWatermark;

        // Tabs & Workspace Container (Chrome-like Drag & Reorder, Close, Add + File Browser Overlay)
        private Panel pnlWorkspace;
        private TabControl tabControl;
        private TabPage tabNotes;
        private TabPage tabAppunti;
        private TabPage tabAddButton;
        private TextBox txtNotes;
        private TextBox txtAppunti;
        private int tabCounter = 1;

        // Gestione Note Precaricate in RAM
        private class NoteEntry
        {
            public string Title;
            public string Content;
            public string SourcePath;
            public bool IsBuiltIn;
        }
        private List<NoteEntry> loadedNotes = new List<NoteEntry>();
        private int activeNoteIndex = 0;
        private int customNoteCounter = 1;
        private bool isUpdatingNoteUI = false;
        private ComboBox cmbLoadedNotes;
        private Button btnRemoveNote;
        private Button btnResetGuide;
        private TextBox txtNoteSearch;
        private int lastNoteSearchIndex = 0;
        private TextBox txtAppuntiSearch;
        private int lastAppuntiSearchIndex = 0;

        // Browser File Interno Protetto (Sostituisce Esplora Risorse / OpenFileDialog / SaveFileDialog)
        private enum FileBrowserMode
        {
            OpenMedia,
            PreloadNotes,
            SaveNote
        }
        private class BrowserItemInfo
        {
            public string FullPath;
            public bool IsDirectory;
        }
        private Panel pnlFileBrowser;
        private Label lblBrowserTitle;
        private FlowLayoutPanel flowBrowserPlaces;
        private TextBox txtBrowserPath;
        private ComboBox cmbBrowserFilter;
        private TextBox txtBrowserSearch;
        private ListView lvBrowserFiles;
        private Panel pnlBrowserSaveRow;
        private TextBox txtBrowserSaveName;
        private Button btnBrowserPrimaryAction;
        private Button btnBrowserSecondaryAction;
        private Button btnBrowserPreloadFolder;
        private Label lblBrowserStatus;
        private FileBrowserMode currentBrowserMode = FileBrowserMode.OpenMedia;
        private string currentBrowserDir;
        private string lastMediaBrowserDir;
        private string lastNotesBrowserDir;
        private bool isUpdatingBrowserFilters = false;

        // Drag & Drop delle schede
        private TabPage dragTab = null;
        private Point dragStartPoint = Point.Empty;
        private ContextMenuStrip tabContextMenu;
        private TabPage contextTargetTab = null;

        // Tooltip & Tray
        private ToolTip toolTip;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private bool isProtected = true;
        private bool allowShowDisplay = false; // Avvio 100% invisibile / nascosto di default
        private bool isFirstTabCreated = false;
        private int lastResponsiveTier = -1;
        private string lastWebShortcutAction = null;
        private long lastWebShortcutTicks = 0;
        private bool isCustomMoving = false;
        private Point dragAnchorScreen;
        private Point dragStartFormLoc;
        private Font fontOpacityNormal = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        private Font fontOpacitySmall = new Font("Segoe UI", 8.0f, FontStyle.Bold);

        protected override void SetVisibleCore(bool value)
        {
            if (!allowShowDisplay)
            {
                value = false;
                if (!this.IsHandleCreated) CreateHandle();
            }
            base.SetVisibleCore(value);
        }

        [STAThread]
        public static void Main()
        {
            WM_SHOW_FIRST_INSTANCE = RegisterWindowMessage("WM_SHOW_PRIVATEVIEWER_FLY");
            bool createdNew;
            singleMutex = new System.Threading.Mutex(true, "Local\\PrivateViewer_Fly_SingleInstance", out createdNew);

            if (!createdNew)
            {
                // Se un'istanza è già aperta, sveglia direttamente la finestra esistente ed esci
                IntPtr existingHwnd = FindWindow(null, "PrivateViewer - by Alex Ponzin (@Ilponz)");
                if (existingHwnd != IntPtr.Zero)
                {
                    PostMessage(existingHwnd, WM_SHOW_FIRST_INSTANCE, IntPtr.Zero, IntPtr.Zero);
                }
                PostMessage((IntPtr)0xffff, WM_SHOW_FIRST_INSTANCE, IntPtr.Zero, IntPtr.Zero);
                return;
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            CleanOrphanedTempSessions();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => { CleanupSessionFolder(); };
            Application.Run(new MainForm());

            GC.KeepAlive(singleMutex);
        }

        public MainForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "PrivateViewer - by Alex Ponzin (@Ilponz)";
            this.Size = new Size(1140, 700);
            this.MinimumSize = new Size(320, 200);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(20, 20, 20);
            this.ForeColor = Color.White;
            this.KeyPreview = true;
            this.AllowDrop = true;
            this.Opacity = 0.0; // Avvio 100% invisibile / nascosto
            this.WindowState = FormWindowState.Minimized; // Avvia ridotto
            this.TopMost = true; // Sempre in primo piano di default
            this.ShowInTaskbar = false; // Invisibile nella barra applicazioni di default (Stealth)

            toolTip = new ToolTip();
            toolTip.AutoPopDelay = 4000;
            toolTip.InitialDelay = 400;
            toolTip.Active = false; // Evita finestre tooltip bianche di sistema non protette da cattura schermo

            // Installa message filter globale per Boss Key (ESC), Ctrl+M, Ctrl+T/W, F11
            Application.AddMessageFilter(this);

            // Setup Tray Icon & Context Menu
            SetupTrayIcon();

            // Setup Menu contestuale tasto destro per le schede
            SetupTabContextMenu();

            // ==========================================
            // 1. Barra Superiore Unica e Compatta (Top Panel)
            // ==========================================
            topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 44;
            topPanel.BackColor = Color.FromArgb(34, 34, 34);
            topPanel.Padding = new Padding(6, 4, 6, 4);

            pnlOpacity = new Panel();
            pnlOpacity.Dock = DockStyle.Right;
            pnlOpacity.Width = 205;
            pnlOpacity.BackColor = Color.FromArgb(50, 50, 50);
            pnlOpacity.BorderStyle = BorderStyle.FixedSingle;

            lblOpacity = new Label();
            lblOpacity.Text = "Opacità: 5%";
            lblOpacity.ForeColor = Color.FromArgb(0, 220, 255);
            lblOpacity.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblOpacity.AutoSize = true;
            lblOpacity.Location = new Point(4, 10);

            tbOpacity = new TrackBar();
            tbOpacity.Minimum = 0; // Trasparenza totale supportata fino a 0%
            tbOpacity.Maximum = 100;
            tbOpacity.Value = 5;
            tbOpacity.TickStyle = TickStyle.None;
            tbOpacity.Size = new Size(100, 30);
            tbOpacity.Location = new Point(96, 6);
            tbOpacity.BackColor = Color.FromArgb(40, 40, 40);
            tbOpacity.Scroll += (s, e) => {
                this.Opacity = tbOpacity.Value / 100.0;
                lblOpacity.Text = tbOpacity.Value == 0 ? "Opacità: 0% (Zero)" : string.Format("Opacità: {0}%", tbOpacity.Value);
            };

            pnlOpacity.Controls.Add(lblOpacity);
            pnlOpacity.Controls.Add(tbOpacity);

            flowTopLeft = new FlowLayoutPanel();
            flowTopLeft.Dock = DockStyle.Fill;
            flowTopLeft.WrapContents = false;
            flowTopLeft.AutoScroll = false;
            flowTopLeft.Padding = new Padding(2);
            flowTopLeft.BackColor = Color.Transparent;

            lblTitle = new Label();
            lblTitle.Text = "🛡️ PrivateViewer";
            lblTitle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(4, 8, 8, 4);

            btnToggleAffinity = new Button();
            btnToggleAffinity.Text = "🛡️ Protetto";
            btnToggleAffinity.BackColor = Color.FromArgb(34, 139, 34);
            btnToggleAffinity.ForeColor = Color.White;
            btnToggleAffinity.FlatStyle = FlatStyle.Flat;
            btnToggleAffinity.FlatAppearance.BorderSize = 0;
            btnToggleAffinity.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnToggleAffinity.Size = new Size(130, 28);
            btnToggleAffinity.Margin = new Padding(3, 4, 4, 4);
            btnToggleAffinity.Cursor = Cursors.Hand;
            btnToggleAffinity.Click += BtnToggleAffinity_Click;
            toolTip.SetToolTip(btnToggleAffinity, "Attiva o disattiva la protezione da registrazione e screenshot");

            // Pulsante strumenti: Visualizzatore PDF e File locali
            btnOpenFile = CreateToolbarButton("📂 File / PDF", 100, 28, Color.FromArgb(55, 55, 55), "Apri un PDF o file locale in modalità protetta");
            btnOpenFile.Click += BtnOpenFile_Click;

            // Pulsante Clic-Attraverso (Click-Through WS_EX_TRANSPARENT)
            btnClickThrough = CreateToolbarButton("🖱️ Clic-Attraverso", 115, 28, Color.FromArgb(48, 48, 48), "Attiva/Disattiva Clic-Attraverso (Ctrl+Alt+X): i clic attraversano la finestra per interagire con le app sotto");
            btnClickThrough.Click += (s, e) => { ToggleClickThrough(); };

            // Pulsante Dark Mode Forzata Universale (Ctrl + Shift + D)
            btnDarkMode = CreateToolbarButton("🌙 Dark [ON]", 95, 28, Color.FromArgb(20, 90, 160), "Attiva/Disattiva Dark Mode forzata su tutti i siti web (Ctrl + Shift + D)");
            btnDarkMode.Click += (s, e) => { ToggleDarkMode(); };

            // Pulsante Panic Exit Istantaneo (Ctrl + Alt + Q)
            btnPanic = CreateToolbarButton("🚨 Panic", 90, 28, Color.FromArgb(160, 30, 30), "Chiusura di emergenza istantanea ed eliminazione totale tracce (Ctrl+Alt+Q)");
            btnPanic.Click += (s, e) => { PanicExit(); };

            btnToggleMenu = CreateToolbarButton("▲ Nascondi", 95, 28, Color.FromArgb(48, 48, 48), "Nascondi questa barra per vedere solo le schede e pagine (Ctrl + M)");
            btnToggleMenu.Click += (s, e) => { ToggleMenuVisibility(); };

            btnMiniMode = CreateToolbarButton("🔍 Minuscola", 95, 28, Color.FromArgb(48, 48, 48), "Riduci la schermata a finestra minuscola / compatta (Ctrl + Shift + M)");
            btnMiniMode.Click += (s, e) => { ToggleMiniMode(); };

            pnlMiniSize = new Panel();
            pnlMiniSize.Width = 175;
            pnlMiniSize.Height = 28;
            pnlMiniSize.Margin = new Padding(4, 4, 4, 4);
            pnlMiniSize.BackColor = Color.FromArgb(48, 48, 48);
            pnlMiniSize.BorderStyle = BorderStyle.FixedSingle;
            pnlMiniSize.Visible = false;

            lblMiniSize = new Label();
            lblMiniSize.Text = "Dim: 320";
            lblMiniSize.ForeColor = Color.FromArgb(255, 185, 0);
            lblMiniSize.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblMiniSize.AutoSize = true;
            lblMiniSize.Location = new Point(4, 5);

            tbMiniSize = new TrackBar();
            tbMiniSize.Minimum = 200;
            tbMiniSize.Maximum = 700;
            tbMiniSize.Value = 320;
            tbMiniSize.TickStyle = TickStyle.None;
            tbMiniSize.Size = new Size(100, 26);
            tbMiniSize.Location = new Point(68, 1);
            tbMiniSize.BackColor = Color.FromArgb(40, 40, 40);
            tbMiniSize.Scroll += (s, e) => {
                if (isMiniMode)
                {
                    int w = tbMiniSize.Value;
                    int h = (int)(w * 0.625);
                    this.Size = new Size(w, h);
                    Rectangle workingArea = Screen.FromControl(this).WorkingArea;
                    this.Location = new Point(workingArea.Right - w - 15, workingArea.Bottom - h - 15);
                    lblMiniSize.Text = string.Format("Dim: {0}", w);
                }
            };

            pnlMiniSize.Controls.Add(lblMiniSize);
            pnlMiniSize.Controls.Add(tbMiniSize);

            chkAlwaysOnTop = new CheckBox();
            chkAlwaysOnTop.Text = "Sempre in primo";
            chkAlwaysOnTop.ForeColor = Color.LightGray;
            chkAlwaysOnTop.Font = new Font("Segoe UI", 9);
            chkAlwaysOnTop.AutoSize = true;
            chkAlwaysOnTop.Checked = true;
            chkAlwaysOnTop.Margin = new Padding(6, 8, 6, 4);
            chkAlwaysOnTop.CheckedChanged += (s, e) => { this.TopMost = chkAlwaysOnTop.Checked; };

            chkHideTaskbar = new CheckBox();
            chkHideTaskbar.Text = "👻 Stealth";
            chkHideTaskbar.ForeColor = Color.YellowGreen;
            chkHideTaskbar.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            chkHideTaskbar.AutoSize = true;
            chkHideTaskbar.Checked = true;
            chkHideTaskbar.Margin = new Padding(6, 8, 6, 4);
            chkHideTaskbar.CheckedChanged += (s, e) => {
                this.ShowInTaskbar = !chkHideTaskbar.Checked;
            };
            toolTip.SetToolTip(chkHideTaskbar, "Invisibile nella barra delle applicazioni di Windows");

            flowTopLeft.Controls.Add(lblTitle);
            flowTopLeft.Controls.Add(btnToggleAffinity);
            flowTopLeft.Controls.Add(btnOpenFile);
            flowTopLeft.Controls.Add(btnClickThrough);
            flowTopLeft.Controls.Add(btnDarkMode);
            flowTopLeft.Controls.Add(btnPanic);
            flowTopLeft.Controls.Add(btnToggleMenu);
            flowTopLeft.Controls.Add(btnMiniMode);
            flowTopLeft.Controls.Add(pnlMiniSize);
            flowTopLeft.Controls.Add(chkAlwaysOnTop);
            flowTopLeft.Controls.Add(chkHideTaskbar);

            topPanel.Controls.Add(flowTopLeft);
            topPanel.Controls.Add(pnlOpacity);

            // ==========================================
            // Mini Bar (Visibile quando la barra è nascosta)
            // ==========================================
            pnlMiniBar = new Panel();
            pnlMiniBar.Dock = DockStyle.Top;
            pnlMiniBar.Height = 26;
            pnlMiniBar.BackColor = Color.FromArgb(20, 20, 20);
            pnlMiniBar.Padding = new Padding(6, 2, 6, 2);
            pnlMiniBar.Visible = false;

            btnRestoreMenu = new Button();
            btnRestoreMenu.Text = "▼ Mostra Barra (Ctrl+M)";
            btnRestoreMenu.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnRestoreMenu.FlatStyle = FlatStyle.Flat;
            btnRestoreMenu.FlatAppearance.BorderSize = 0;
            btnRestoreMenu.BackColor = Color.FromArgb(35, 35, 35);
            btnRestoreMenu.ForeColor = Color.FromArgb(0, 168, 255);
            btnRestoreMenu.Size = new Size(160, 22);
            btnRestoreMenu.Location = new Point(6, 2);
            btnRestoreMenu.Cursor = Cursors.Hand;
            btnRestoreMenu.Click += (s, e) => { ToggleMenuVisibility(); };
            toolTip.SetToolTip(btnRestoreMenu, "Riapre la barra superiore dei comandi (Ctrl + M)");

            lblMiniShortcuts = new Label();
            lblMiniShortcuts.Text = "💡 [Ctrl+M] Barra | [Ctrl+Alt+Q] Panic | [Ctrl+Alt+X] Clic-Passa | [Ctrl+Shift+D] Dark | [Ctrl+Alt+0] 0% | [Ctrl+↑/↓] Opacità | [ESC] Boss";
            lblMiniShortcuts.Font = new Font("Segoe UI", 8.5f);
            lblMiniShortcuts.ForeColor = Color.DarkGray;
            lblMiniShortcuts.Dock = DockStyle.Right;
            lblMiniShortcuts.AutoSize = true;

            pnlMiniBar.Controls.Add(btnRestoreMenu);
            pnlMiniBar.Controls.Add(lblMiniShortcuts);

            // ==========================================
            // 2. Barra Inferiore Watermark & Autore
            // ==========================================
            bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 24;
            bottomPanel.BackColor = Color.FromArgb(16, 16, 16);
            bottomPanel.Padding = new Padding(6, 2, 6, 2);

            lblFooterStatus = new Label();
            lblFooterStatus.Text = "🔒 Trascina le schede per riordinarle | Click rotellina per chiudere | Trascina file/PDF per aprirli";
            lblFooterStatus.Font = new Font("Segoe UI", 8.5f);
            lblFooterStatus.ForeColor = Color.DarkGray;
            lblFooterStatus.Dock = DockStyle.Left;
            lblFooterStatus.AutoSize = true;

            lnkWatermark = new LinkLabel();
            lnkWatermark.Text = "⚡ Ideato da Alex Ponzin (@Ilponz)";
            lnkWatermark.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lnkWatermark.LinkColor = Color.FromArgb(0, 168, 255);
            lnkWatermark.ActiveLinkColor = Color.DeepSkyBlue;
            lnkWatermark.VisitedLinkColor = Color.FromArgb(0, 168, 255);
            lnkWatermark.Dock = DockStyle.Right;
            lnkWatermark.AutoSize = true;
            lnkWatermark.Cursor = Cursors.Hand;
            lnkWatermark.LinkClicked += (s, e) => {
                try { Process.Start(REPO_URL); } catch { }
            };
            toolTip.SetToolTip(lnkWatermark, "Visita il repository ufficiale di Alex Ponzin su GitHub");

            bottomPanel.Controls.Add(lblFooterStatus);
            bottomPanel.Controls.Add(lnkWatermark);

            // ==========================================
            // 3. Tab Control (Stile Chrome: Drag, Reorder, Add, Close)
            // ==========================================
            tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            tabControl.Font = new Font("Segoe UI", 9.5f);
            tabControl.AllowDrop = true;

            // Eventi per Drag and Drop delle schede (Spostare come in Chrome)
            tabControl.MouseDown += TabControl_MouseDown;
            tabControl.MouseMove += TabControl_MouseMove;
            tabControl.MouseUp += TabControl_MouseUp;
            tabControl.MouseDoubleClick += TabControl_MouseDoubleClick;

            // --- SCHEDA 1: NOTE, SCORCIATOIE & NOTE PRECARICATE ---
            tabNotes = new TabPage("📝 Note & Scorciatoie");
            tabNotes.BackColor = Color.FromArgb(20, 20, 20);

            loadedNotes.Clear();
            loadedNotes.Add(new NoteEntry {
                Title = "🛡️ Guida & Scorciatoie",
                Content = DEFAULT_NOTES_CONTENT,
                SourcePath = null,
                IsBuiltIn = true
            });
            activeNoteIndex = 0;

            FlowLayoutPanel notesToolbar = CreateNotesToolbar();

            cmbLoadedNotes = new ComboBox();
            cmbLoadedNotes.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLoadedNotes.FlatStyle = FlatStyle.Flat;
            cmbLoadedNotes.BackColor = Color.FromArgb(45, 45, 45);
            cmbLoadedNotes.ForeColor = Color.White;
            cmbLoadedNotes.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            cmbLoadedNotes.Width = 185;
            cmbLoadedNotes.Margin = new Padding(2, 3, 4, 2);
            cmbLoadedNotes.SelectedIndexChanged += (s, e) => {
                if (!isUpdatingNoteUI && cmbLoadedNotes.SelectedIndex >= 0)
                {
                    SwitchToNote(cmbLoadedNotes.SelectedIndex);
                }
            };

            Button btnPreloadNotes = CreateToolbarButton("📥 Precarica", 96, 26, Color.FromArgb(25, 100, 150), "Precarica uno o più file di note (.txt/.md) in memoria usando il browser interno protetto");
            btnPreloadNotes.Click += (s, e) => { OpenProtectedFileBrowser(FileBrowserMode.PreloadNotes); };

            Button btnNewNote = CreateToolbarButton("➕ Nuova", 78, 26, Color.FromArgb(55, 55, 55), "Crea una nuova nota vuota in memoria");
            btnNewNote.Click += (s, e) => { CreateBlankNote(); };

            btnRemoveNote = CreateToolbarButton("✖ Chiudi", 76, 26, Color.FromArgb(110, 45, 45), "Rimuovi la nota selezionata dalla memoria");
            btnRemoveNote.Enabled = false;
            btnRemoveNote.Click += (s, e) => { RemoveActiveNote(); };

            Button btnSaveNotes = CreateToolbarButton("💾 Salva", 74, 26, Color.FromArgb(55, 55, 55), "Salva la nota corrente su file tramite il browser interno protetto");
            btnSaveNotes.Click += (s, e) => { OpenProtectedFileBrowser(FileBrowserMode.SaveNote); };

            Button btnClearNotes = CreateToolbarButton("🗑️ Pulisci", 78, 26, Color.FromArgb(55, 55, 55), "Cancella il testo della nota corrente");
            btnClearNotes.Click += (s, e) => { txtNotes.Clear(); };

            btnResetGuide = CreateToolbarButton("📋 Guida", 76, 26, Color.FromArgb(45, 45, 45), "Mostra e ripristina la guida e le scorciatoie di default");
            btnResetGuide.Click += (s, e) => {
                loadedNotes[0].Content = DEFAULT_NOTES_CONTENT;
                SwitchToNote(0);
            };

            txtNoteSearch = CreateNoteSearchBox("Cerca una parola nelle note correnti (Invio o Ctrl+F)", () => {
                FindNextInTextBox(txtNotes, txtNoteSearch.Text, ref lastNoteSearchIndex);
            });

            Button btnSearchNote = CreateToolbarButton("🔍 Cerca", 74, 26, Color.FromArgb(50, 50, 50), "Trova la prossima occorrenza nelle note");
            btnSearchNote.Click += (s, e) => { FindNextInTextBox(txtNotes, txtNoteSearch.Text, ref lastNoteSearchIndex); };

            notesToolbar.Controls.Add(cmbLoadedNotes);
            notesToolbar.Controls.Add(btnPreloadNotes);
            notesToolbar.Controls.Add(btnNewNote);
            notesToolbar.Controls.Add(btnRemoveNote);
            notesToolbar.Controls.Add(btnSaveNotes);
            notesToolbar.Controls.Add(btnClearNotes);
            notesToolbar.Controls.Add(btnResetGuide);
            notesToolbar.Controls.Add(txtNoteSearch);
            notesToolbar.Controls.Add(btnSearchNote);

            txtNotes = CreateNotesTextBox(DEFAULT_NOTES_CONTENT);
            txtNotes.TextChanged += (s, e) => {
                if (!isUpdatingNoteUI && activeNoteIndex >= 0 && activeNoteIndex < loadedNotes.Count)
                {
                    loadedNotes[activeNoteIndex].Content = txtNotes.Text;
                }
            };

            RefreshNotesComboBox();

            tabNotes.Controls.Add(txtNotes);
            tabNotes.Controls.Add(notesToolbar);
            tabControl.TabPages.Add(tabNotes);

            // --- SCHEDA 2: APPUNTI INCORPORATI IN RAM (Soluzioni_compatte_VeraCrypt.txt) ---
            tabAppunti = new TabPage(EMBEDDED_APPUNTI_TITLE);
            tabAppunti.BackColor = Color.FromArgb(20, 20, 20);

            FlowLayoutPanel appuntiToolbar = CreateNotesToolbar();

            Label lblAppuntiBadge = new Label();
            lblAppuntiBadge.Text = "📄 Guida Completa VeraCrypt (in RAM)";
            lblAppuntiBadge.ForeColor = Color.Silver;
            lblAppuntiBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblAppuntiBadge.AutoSize = true;
            lblAppuntiBadge.Margin = new Padding(4, 6, 8, 2);

            Button btnCopyAppunti = CreateToolbarButton("📋 Copia tutto", 96, 26, Color.FromArgb(25, 100, 150), "Copia l'intero testo degli appunti negli appunti di sistema");
            btnCopyAppunti.Click += (s, e) => {
                try
                {
                    if (!string.IsNullOrEmpty(txtAppunti.Text))
                        Clipboard.SetText(txtAppunti.Text);
                }
                catch { }
            };

            Button btnResetAppunti = CreateToolbarButton("🔄 Ripristina", 90, 26, Color.FromArgb(45, 45, 45), "Ripristina il contenuto originale degli appunti incorporati");
            btnResetAppunti.Click += (s, e) => {
                txtAppunti.Text = EMBEDDED_APPUNTI_CONTENT;
                txtAppunti.SelectionStart = 0;
                txtAppunti.SelectionLength = 0;
                lastAppuntiSearchIndex = 0;
            };

            txtAppuntiSearch = CreateNoteSearchBox("Cerca una parola negli appunti VeraCrypt (Invio o Ctrl+F)", () => {
                FindNextInTextBox(txtAppunti, txtAppuntiSearch.Text, ref lastAppuntiSearchIndex);
            });

            Button btnSearchAppunti = CreateToolbarButton("🔍 Cerca", 74, 26, Color.FromArgb(50, 50, 50), "Trova la prossima occorrenza negli appunti");
            btnSearchAppunti.Click += (s, e) => { FindNextInTextBox(txtAppunti, txtAppuntiSearch.Text, ref lastAppuntiSearchIndex); };

            appuntiToolbar.Controls.Add(lblAppuntiBadge);
            appuntiToolbar.Controls.Add(btnCopyAppunti);
            appuntiToolbar.Controls.Add(btnResetAppunti);
            appuntiToolbar.Controls.Add(txtAppuntiSearch);
            appuntiToolbar.Controls.Add(btnSearchAppunti);

            txtAppunti = CreateNotesTextBox(EMBEDDED_APPUNTI_CONTENT);

            tabAppunti.Controls.Add(txtAppunti);
            tabAppunti.Controls.Add(appuntiToolbar);
            tabControl.TabPages.Add(tabAppunti);

            // --- SCHEDA PERMANENTE [+] IN STILE CHROME ---
            tabAddButton = new TabPage(" ➕ ");
            tabAddButton.ToolTipText = "Nuova Scheda (Ctrl + T)";
            tabControl.TabPages.Add(tabAddButton);

            tabControl.SelectedIndexChanged += (s, e) => {
                if (tabControl.SelectedTab == tabAddButton && !isAddingTab)
                {
                    isAddingTab = true;
                    this.BeginInvoke((Action)(() => {
                        try
                        {
                            AddNewBrowserTab("https://www.google.com");
                        }
                        finally
                        {
                            isAddingTab = false;
                        }
                    }));
                }
            };

            pnlWorkspace = new Panel();
            pnlWorkspace.Dock = DockStyle.Fill;
            pnlWorkspace.BackColor = Color.FromArgb(20, 20, 20);
            pnlWorkspace.Controls.Add(tabControl);
            BuildProtectedFileBrowser();
            pnlWorkspace.Controls.Add(pnlFileBrowser);

            this.Controls.Add(pnlWorkspace);
            this.Controls.Add(bottomPanel);
            this.Controls.Add(pnlMiniBar);
            this.Controls.Add(topPanel);

            // Supporto Drag and Drop di file (.txt/.md in Note, PDF/immagini/html nel Browser)
            this.DragEnter += (s, e) => {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
            };
            this.DragDrop += (s, e) => {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    bool loadedTextNote = false;
                    foreach (string file in files)
                    {
                        if (File.Exists(file) && IsNoteTextFile(file))
                        {
                            PreloadNoteFile(file, true);
                            loadedTextNote = true;
                        }
                        else if (File.Exists(file))
                        {
                            AddNewBrowserTab(new Uri(file).AbsoluteUri);
                        }
                    }
                    if (loadedTextNote && tabNotes != null)
                    {
                        tabControl.SelectedTab = tabNotes;
                    }
                }
            };

            // Inizializzazione Display Affinity, Dark Title Bar e prima scheda
            this.HandleCreated += (s, e) => {
                ApplyProtection(isProtected);
                ApplyDarkTitleBar();
                if (!isFirstTabCreated)
                {
                    isFirstTabCreated = true;
                    AddNewBrowserTab("https://www.google.com", false);
                    if (tabNotes != null) tabControl.SelectedTab = tabNotes;
                }
            };

            this.Load += (s, e) => {
                if (!isFirstTabCreated)
                {
                    isFirstTabCreated = true;
                    AddNewBrowserTab("https://www.google.com", false);
                }
                AutoPreloadAdjacentNotesFolder();
                if (tabNotes != null) tabControl.SelectedTab = tabNotes;
                UpdateToolbarResponsive(this.ClientSize.Width, true);
            };
        }

        // ==============================================================================
        // GESTIONE TRASCINAMENTO, RIORDINO E CHIUSURA SCHEDE (STILE BROWSER REALE)
        // ==============================================================================
        private void TabControl_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                for (int i = 0; i < tabControl.TabCount; i++)
                {
                    if (tabControl.GetTabRect(i).Contains(e.Location))
                    {
                        if (tabControl.TabPages[i] != tabAddButton)
                        {
                            dragStartPoint = e.Location;
                            dragTab = tabControl.TabPages[i];
                        }
                        break;
                    }
                }
            }
            else if (e.Button == MouseButtons.Middle)
            {
                for (int i = 0; i < tabControl.TabCount; i++)
                {
                    if (tabControl.GetTabRect(i).Contains(e.Location))
                    {
                        TabPage target = tabControl.TabPages[i];
                        if (!IsStaticNonBrowserTab(target))
                        {
                            CloseBrowserTab(target);
                        }
                        break;
                    }
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                for (int i = 0; i < tabControl.TabCount; i++)
                {
                    if (tabControl.GetTabRect(i).Contains(e.Location))
                    {
                        TabPage target = tabControl.TabPages[i];
                        if (target != tabAddButton)
                        {
                            contextTargetTab = target;
                            tabControl.SelectedTab = target;
                            tabContextMenu.Show(tabControl, e.Location);
                        }
                        break;
                    }
                }
            }
        }

        private void TabControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && dragTab != null && dragTab != tabAddButton)
            {
                if (Math.Abs(e.X - dragStartPoint.X) > 8 || Math.Abs(e.Y - dragStartPoint.Y) > 8)
                {
                    for (int i = 0; i < tabControl.TabCount; i++)
                    {
                        Rectangle rect = tabControl.GetTabRect(i);
                        TabPage hoverTab = tabControl.TabPages[i];

                        if (rect.Contains(e.Location) && hoverTab != dragTab && hoverTab != tabAddButton)
                        {
                            int targetIdx = i;
                            tabControl.TabPages.Remove(dragTab);
                            tabControl.TabPages.Insert(targetIdx, dragTab);
                            tabControl.SelectedTab = dragTab;
                            dragStartPoint = e.Location;
                            break;
                        }
                    }
                }
            }
        }

        private void TabControl_MouseUp(object sender, MouseEventArgs e)
        {
            dragTab = null;
            dragStartPoint = Point.Empty;
        }

        private void TabControl_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                bool onTab = false;
                for (int i = 0; i < tabControl.TabCount; i++)
                {
                    if (tabControl.GetTabRect(i).Contains(e.Location))
                    {
                        onTab = true;
                        break;
                    }
                }
                if (!onTab)
                {
                    AddNewBrowserTab("https://www.google.com");
                }
            }
        }

        private void SetupTabContextMenu()
        {
            tabContextMenu = new ContextMenuStrip();
            tabContextMenu.Opened += (s, e) => { ProtectHwnd(tabContextMenu.Handle); };
            tabContextMenu.Items.Add("➕ Nuova Scheda (Ctrl+T)", null, (s, e) => AddNewBrowserTab("https://www.google.com"));
            tabContextMenu.Items.Add("📄 Duplica Scheda", null, (s, e) => {
                if (contextTargetTab != null && !IsStaticNonBrowserTab(contextTargetTab))
                {
                    DuplicateBrowserTab(contextTargetTab);
                }
            });
            tabContextMenu.Items.Add("🔄 Ricarica (F5)", null, (s, e) => {
                if (contextTargetTab != null)
                {
                    ReloadBrowserTab(contextTargetTab);
                }
            });
            tabContextMenu.Items.Add(new ToolStripSeparator());
            tabContextMenu.Items.Add("✕ Chiudi Scheda (Ctrl+W)", null, (s, e) => {
                if (contextTargetTab != null && !IsStaticNonBrowserTab(contextTargetTab))
                {
                    CloseBrowserTab(contextTargetTab);
                }
            });
            tabContextMenu.Items.Add("🚫 Chiudi le altre schede", null, (s, e) => {
                if (contextTargetTab != null && !IsStaticNonBrowserTab(contextTargetTab))
                {
                    CloseOtherTabs(contextTargetTab);
                }
            });
            tabContextMenu.Items.Add(new ToolStripSeparator());
            tabContextMenu.Items.Add("⬅️ Sposta a Sinistra", null, (s, e) => {
                if (contextTargetTab != null) MoveTabRelative(contextTargetTab, -1);
            });
            tabContextMenu.Items.Add("➡️ Sposta a Destra", null, (s, e) => {
                if (contextTargetTab != null) MoveTabRelative(contextTargetTab, 1);
            });
        }

        private void MoveTabRelative(TabPage tab, int direction)
        {
            if (tab == tabAddButton) return;
            int curIdx = tabControl.TabPages.IndexOf(tab);
            int newIdx = curIdx + direction;
            int addIdx = tabControl.TabPages.IndexOf(tabAddButton);

            if (newIdx >= 0 && newIdx < addIdx)
            {
                tabControl.TabPages.Remove(tab);
                tabControl.TabPages.Insert(newIdx, tab);
                tabControl.SelectedTab = tab;
            }
        }

        private void DuplicateBrowserTab(TabPage sourceTab)
        {
            string url = "https://www.google.com";
            foreach (Control c in sourceTab.Controls)
            {
                if (c is WebView2)
                {
                    var wv = (WebView2)c;
                    if (wv.Source != null)
                    {
                        url = wv.Source.ToString();
                    }
                    break;
                }
            }
            AddNewBrowserTab(url);
        }

        private void ReloadBrowserTab(TabPage tab)
        {
            foreach (Control c in tab.Controls)
            {
                if (c is WebView2)
                {
                    var wv = (WebView2)c;
                    if (wv.CoreWebView2 != null) wv.Reload();
                    break;
                }
            }
        }

        private void CloseOtherTabs(TabPage keepTab)
        {
            var toClose = new List<TabPage>();
            foreach (TabPage t in tabControl.TabPages)
            {
                if (t != keepTab && !IsStaticNonBrowserTab(t))
                {
                    toClose.Add(t);
                }
            }
            foreach (var t in toClose)
            {
                CloseBrowserTab(t);
            }
        }

        // ==============================================================================
        // DARK TITLE BAR NATIVA WINDOWS
        // ==============================================================================
        private void ApplyDarkTitleBar()
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(this.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(this.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref dark, sizeof(int));
                }

                int captionColor = 0x00141414;
                DwmSetWindowAttribute(this.Handle, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));

                int textColor = 0x00FFFFFF;
                DwmSetWindowAttribute(this.Handle, DWMWA_TEXT_COLOR, ref textColor, sizeof(int));
            }
            catch { }
        }

        // ==============================================================================
        // MODALITÀ FOCUS / NASCONDI BARRA (Mostra solo le pagine web)
        // ==============================================================================
        public void ToggleMenuVisibility()
        {
            if (isFullScreen)
            {
                ToggleFullScreen();
            }
            isMenuHidden = !isMenuHidden;
            topPanel.Visible = !isMenuHidden;
            pnlMiniBar.Visible = isMenuHidden;
            UpdateToolbarResponsive(this.ClientSize.Width, true);
        }

        public void ToggleFullScreen()
        {
            isFullScreen = !isFullScreen;
            if (isFullScreen)
            {
                prevWindowState = this.WindowState;
                prevBorderStyle = this.FormBorderStyle;
                this.FormBorderStyle = FormBorderStyle.None;
                this.WindowState = FormWindowState.Maximized;
                topPanel.Visible = false;
                pnlMiniBar.Visible = false;
                bottomPanel.Visible = false;
            }
            else
            {
                this.FormBorderStyle = prevBorderStyle;
                this.WindowState = prevWindowState;
                topPanel.Visible = !isMenuHidden;
                pnlMiniBar.Visible = isMenuHidden;
                bottomPanel.Visible = true;
            }
        }

        public void ToggleMiniMode()
        {
            this.SuspendLayout();
            try
            {
                if (!isMiniMode)
                {
                    if (isFullScreen)
                    {
                        ToggleFullScreen();
                    }
                    if (this.WindowState == FormWindowState.Maximized)
                    {
                        this.WindowState = FormWindowState.Normal;
                    }
                    prevNormalSize = this.Size;
                    prevNormalLocation = this.Location;

                    this.MinimumSize = new Size(180, 120);
                    int targetW = tbMiniSize != null ? tbMiniSize.Value : 320;
                    int targetH = (int)(targetW * 0.625);

                    // Posiziona in basso a destra sopra l'area di lavoro in un'unica operazione atomica
                    Rectangle workingArea = Screen.FromControl(this).WorkingArea;
                    this.SetBounds(workingArea.Right - targetW - 15, workingArea.Bottom - targetH - 15, targetW, targetH);

                    isMiniMode = true;

                    // Mostra slider di ridimensionamento e nascondi pulsanti ingombranti
                    if (lblTitle != null) lblTitle.Visible = false;
                    if (btnToggleAffinity != null) btnToggleAffinity.Visible = false;
                    if (btnOpenFile != null) btnOpenFile.Visible = false;
                    if (btnClickThrough != null) btnClickThrough.Visible = false;
                    if (btnDarkMode != null) btnDarkMode.Visible = false;
                    if (btnPanic != null) btnPanic.Visible = false;
                    if (btnToggleMenu != null) btnToggleMenu.Visible = false;
                    if (chkAlwaysOnTop != null) chkAlwaysOnTop.Visible = false;
                    if (chkHideTaskbar != null) chkHideTaskbar.Visible = false;
                    if (pnlMiniSize != null) pnlMiniSize.Visible = true;

                    if (btnMiniMode != null)
                    {
                        btnMiniMode.Text = "🔍 Ingrandisci";
                        btnMiniMode.BackColor = Color.FromArgb(180, 90, 0);
                        toolTip.SetToolTip(btnMiniMode, "Ripristina le dimensioni normali (Ctrl + Shift + M)");
                    }
                }
                else
                {
                    isMiniMode = false;
                    if (pnlMiniSize != null) pnlMiniSize.Visible = false;
                    if (btnToggleAffinity != null) btnToggleAffinity.Visible = true;
                    if (btnOpenFile != null) btnOpenFile.Visible = true;
                    if (btnClickThrough != null) btnClickThrough.Visible = true;
                    if (btnDarkMode != null) btnDarkMode.Visible = true;
                    if (btnPanic != null) btnPanic.Visible = true;
                    if (btnToggleMenu != null) btnToggleMenu.Visible = true;

                    this.MinimumSize = new Size(320, 200);
                    if (prevNormalLocation.X >= 0 && prevNormalLocation.Y >= 0)
                    {
                        this.SetBounds(prevNormalLocation.X, prevNormalLocation.Y, prevNormalSize.Width, prevNormalSize.Height);
                    }
                    else
                    {
                        this.Size = prevNormalSize;
                    }
                    UpdateToolbarResponsive(this.ClientSize.Width, true);

                    if (btnMiniMode != null)
                    {
                        btnMiniMode.Text = "🔍 Minuscola";
                        btnMiniMode.BackColor = Color.FromArgb(48, 48, 48);
                        toolTip.SetToolTip(btnMiniMode, "Riduci la schermata a finestra minuscola (Ctrl + Shift + M)");
                    }
                }
            }
            finally
            {
                this.ResumeLayout(true);
            }
        }

        // ==============================================================================
        // GESTIONE HOTKEY GLOBALI & MODALITÀ SPECIALI (Clic-Attraverso, Dark Mode, Panic)
        // ==============================================================================
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                // Registra hotkey globali non in conflitto con Windows né con Office/browser (Ctrl+Alt)
                RegisterHotKey(this.Handle, HOTKEY_CLICKTHROUGH, MOD_CONTROL | MOD_ALT, (uint)Keys.X);
                RegisterHotKey(this.Handle, HOTKEY_PANIC, MOD_CONTROL | MOD_ALT, (uint)Keys.Q);
                RegisterHotKey(this.Handle, HOTKEY_OPACITY_ZERO, MOD_CONTROL | MOD_ALT, (uint)Keys.D0);
                RegisterHotKey(this.Handle, HOTKEY_OPACITY_FULL, MOD_CONTROL | MOD_ALT, (uint)Keys.D9);
                RegisterHotKey(this.Handle, HOTKEY_TOGGLE_SHOW, MOD_CONTROL | MOD_ALT, (uint)Keys.P);
            }
            catch { }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try
            {
                UnregisterHotKey(this.Handle, HOTKEY_CLICKTHROUGH);
                UnregisterHotKey(this.Handle, HOTKEY_PANIC);
                UnregisterHotKey(this.Handle, HOTKEY_OPACITY_ZERO);
                UnregisterHotKey(this.Handle, HOTKEY_OPACITY_FULL);
                UnregisterHotKey(this.Handle, HOTKEY_TOGGLE_SHOW);
            }
            catch { }
            base.OnHandleDestroyed(e);
        }

        public void ToggleClickThrough()
        {
            isClickThrough = !isClickThrough;
            int currentStyle = GetWindowExStyle(this.Handle);
            if (isClickThrough)
            {
                SetWindowExStyle(this.Handle, currentStyle | WS_EX_LAYERED | WS_EX_TRANSPARENT);
                if (btnClickThrough != null)
                {
                    btnClickThrough.BackColor = Color.FromArgb(190, 85, 0);
                }
                toolTip.SetToolTip(btnClickThrough, "Clic-Attraverso ATTIVO: i clic attraversano la finestra!\nPremi [Ctrl+Alt+X] per disattivare.");
            }
            else
            {
                SetWindowExStyle(this.Handle, currentStyle & ~WS_EX_TRANSPARENT);
                if (btnClickThrough != null)
                {
                    btnClickThrough.BackColor = Color.FromArgb(48, 48, 48);
                }
                toolTip.SetToolTip(btnClickThrough, "Attiva modalità Clic-Attraverso (Ctrl+Alt+X): i clic attraversano la finestra");
            }
            UpdateToolbarResponsive(this.ClientSize.Width, true);
        }

        public void PanicExit()
        {
            try
            {
                this.Opacity = 0.0;
                ShowWindow(this.Handle, SW_HIDE);
                this.Visible = false;
            }
            catch { }

            try
            {
                Application.RemoveMessageFilter(this);
            }
            catch { }

            if (trayIcon != null)
            {
                try
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
                catch { }
            }

            try { Clipboard.Clear(); } catch { }

            try
            {
                if (loadedNotes != null) loadedNotes.Clear();
                if (txtNotes != null) txtNotes.Clear();
                if (txtAppunti != null) txtAppunti.Clear();
                if (txtNoteSearch != null) txtNoteSearch.Clear();
                if (txtAppuntiSearch != null) txtAppuntiSearch.Clear();
                if (txtBrowserPath != null) txtBrowserPath.Clear();
                if (txtBrowserSearch != null) txtBrowserSearch.Clear();
                if (txtBrowserSaveName != null) txtBrowserSaveName.Clear();
                if (lvBrowserFiles != null) lvBrowserFiles.Items.Clear();
                currentBrowserDir = null;
                lastMediaBrowserDir = null;
                lastNotesBrowserDir = null;
            }
            catch { }

            try
            {
                UnregisterHotKey(this.Handle, HOTKEY_CLICKTHROUGH);
                UnregisterHotKey(this.Handle, HOTKEY_PANIC);
                UnregisterHotKey(this.Handle, HOTKEY_OPACITY_ZERO);
                UnregisterHotKey(this.Handle, HOTKEY_OPACITY_FULL);
                UnregisterHotKey(this.Handle, HOTKEY_TOGGLE_SHOW);
            }
            catch { }

            DisposeAllWebViews(true);
            CleanupSessionFolder();

            Environment.Exit(0);
        }

        public void ToggleDarkMode()
        {
            isForcedDark = !isForcedDark;
            UpdateDarkModeUI();
            ApplyDarkModeToAllTabs(isForcedDark);
        }

        private void UpdateDarkModeUI()
        {
            if (btnDarkMode != null)
            {
                btnDarkMode.BackColor = isForcedDark ? Color.FromArgb(20, 90, 160) : Color.FromArgb(48, 48, 48);
            }
            UpdateToolbarResponsive(this.ClientSize.Width, true);
        }

        private void ApplyDarkModeToTab(WebView2 wv, bool enable)
        {
            if (wv == null || wv.CoreWebView2 == null) return;
            string js;
            if (enable)
            {
                js = @"(function(){
                    var el = document.getElementById('pv-dark-mode-style');
                    if (!el) {
                        el = document.createElement('style');
                        el.id = 'pv-dark-mode-style';
                        el.textContent = 'html { filter: invert(90%) hue-rotate(180deg) !important; background-color: #121212 !important; } img, video, canvas, svg, picture, [style*=""background-image""] { filter: invert(100%) hue-rotate(180deg) !important; }';
                        (document.head || document.documentElement).appendChild(el);
                    }
                })();";
            }
            else
            {
                js = @"(function(){
                    var el = document.getElementById('pv-dark-mode-style');
                    if (el) el.remove();
                })();";
            }
            try { wv.CoreWebView2.ExecuteScriptAsync(js); } catch { }
        }

        private void ApplyDarkModeToAllTabs(bool enable)
        {
            try
            {
                foreach (TabPage tab in tabControl.TabPages)
                {
                    foreach (Control c in tab.Controls)
                    {
                        if (c is WebView2)
                        {
                            ApplyDarkModeToTab((WebView2)c, enable);
                        }
                    }
                }
            }
            catch { }
        }

        public void SetOpacityExplicit(int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            if (tbOpacity != null) tbOpacity.Value = clamped;
            this.Opacity = clamped / 100.0;
            if (lblOpacity != null)
            {
                lblOpacity.Text = clamped == 0 ? "Opacità: 0% (Zero)" : string.Format("Opacità: {0}%", clamped);
            }
        }

        private void SetupTrayIcon()
        {
            trayMenu = new ContextMenuStrip();
            var itemShow = trayMenu.Items.Add("Mostra PrivateViewer (Ctrl+Alt+P)", null, (s, e) => RestoreWindow());
            itemShow.Font = new Font(trayMenu.Font, FontStyle.Bold);
            trayMenu.Items.Add("Nascondi nella Tray (ESC)", null, (s, e) => HideToTray());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Schermata Minuscola On/Off (Ctrl+Shift+M)", null, (s, e) => {
                RestoreWindow();
                ToggleMiniMode();
            });
            trayMenu.Items.Add("Mostra/Nascondi Barra (Ctrl+M)", null, (s, e) => {
                RestoreWindow();
                ToggleMenuVisibility();
            });
            trayMenu.Items.Add("Nuova Scheda (Ctrl+T)", null, (s, e) => {
                RestoreWindow();
                AddNewBrowserTab("https://www.google.com");
            });
            trayMenu.Items.Add("Protezione Cattura On/Off", null, (s, e) => ApplyProtection(!isProtected));
            trayMenu.Items.Add("Clic-Attraverso On/Off (Ctrl+Alt+X)", null, (s, e) => ToggleClickThrough());
            trayMenu.Items.Add("Dark Mode Forzata On/Off (Ctrl+Shift+D)", null, (s, e) => ToggleDarkMode());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Opacità al 100% (Ctrl+Alt+9)", null, (s, e) => {
                RestoreWindow();
                SetOpacityExplicit(100);
            });
            trayMenu.Items.Add("Opacità 0% Completamente Trasparente (Ctrl+Alt+0)", null, (s, e) => {
                SetOpacityExplicit(0);
            });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("🚨 Panic Exit - Elimina Tracce (Ctrl+Alt+Q)", null, (s, e) => PanicExit());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Esci da PrivateViewer", null, (s, e) => {
                trayIcon.Visible = false;
                Application.Exit();
            });

            trayIcon = new NotifyIcon();
            trayIcon.Text = "PrivateViewer - Alex Ponzin (Clicca per mostrare)";
            trayIcon.Icon = SystemIcons.Shield;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;

            trayIcon.Click += (s, e) => {
                if (e is MouseEventArgs && ((MouseEventArgs)e).Button == MouseButtons.Left)
                {
                    ToggleWindowFromTray();
                }
            };
            trayIcon.DoubleClick += (s, e) => {
                RestoreWindow();
            };
        }

        private Button CreateToolbarButton(string text, int width, int height, Color backColor, string tip)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = backColor;
            btn.ForeColor = Color.White;
            btn.Size = new Size(width, height);
            btn.Margin = new Padding(3, 2, 3, 2);
            btn.Cursor = Cursors.Hand;
            toolTip.SetToolTip(btn, tip);
            return btn;
        }

        // ==============================================================================
        // RIDIMENSIONAMENTO RESPONSIVE OTTIMIZZATO DELLA BARRA COMANDI & STRUMENTI
        // Proporziona icone, testo e pulsanti con 4 breakpoint fino a 320px
        // ==============================================================================
        private void SetToolbarItem(Button btn, string text, int width, int horizontalMargin)
        {
            if (btn == null) return;
            btn.Text = text;
            btn.Width = width;
            btn.Margin = new Padding(horizontalMargin, 4, horizontalMargin, 4);
        }

        private void UpdateToolbarResponsive(int width)
        {
            UpdateToolbarResponsive(width, false);
        }

        private void UpdateToolbarResponsive(int width, bool forceUpdate)
        {
            if (topPanel == null || flowTopLeft == null || btnToggleAffinity == null) return;
            if (isMiniMode) return;

            int mainTier = width >= 980 ? 1 : (width >= 720 ? 2 : (width >= 480 ? 3 : 4));
            int miniTier = width < 540 ? 0 : (width < 800 ? 1 : 2);
            int compositeTier = mainTier * 10 + miniTier;

            if (!forceUpdate && compositeTier == lastResponsiveTier) return;
            lastResponsiveTier = compositeTier;

            topPanel.SuspendLayout();
            try
            {
                if (mainTier == 1) // Desktop esteso (width >= 980)
                {
                    if (lblTitle != null)
                    {
                        lblTitle.Visible = true;
                        lblTitle.Text = "🛡️ PrivateViewer";
                    }

                    SetToolbarItem(btnToggleAffinity, isProtected ? "🛡️ Protetto" : "⚠️ Non Protetto", 115, 3);
                    SetToolbarItem(btnOpenFile, "📂 File / PDF", 95, 3);
                    SetToolbarItem(btnClickThrough, isClickThrough ? "🖱️ Clic Passa [ON]" : "🖱️ Clic-Passa", 110, 3);
                    SetToolbarItem(btnDarkMode, isForcedDark ? "🌙 Dark [ON]" : "☀️ Dark [OFF]", 100, 3);
                    SetToolbarItem(btnPanic, "🚨 Panic", 80, 3);
                    SetToolbarItem(btnToggleMenu, "▲ Nascondi", 85, 3);
                    SetToolbarItem(btnMiniMode, "🔍 Minuscola", 90, 3);

                    if (chkAlwaysOnTop != null) { chkAlwaysOnTop.Visible = true; chkAlwaysOnTop.Text = "Sempre in primo"; }
                    if (chkHideTaskbar != null) { chkHideTaskbar.Visible = true; chkHideTaskbar.Text = "👻 Stealth"; }

                    if (pnlOpacity != null)
                    {
                        pnlOpacity.Width = 205;
                        if (lblOpacity != null) { lblOpacity.Visible = true; lblOpacity.Location = new Point(4, 10); lblOpacity.Font = fontOpacityNormal; }
                        if (tbOpacity != null) { tbOpacity.Size = new Size(100, 30); tbOpacity.Location = new Point(96, 6); }
                    }

                    if (lblFooterStatus != null)
                    {
                        lblFooterStatus.Visible = true;
                        lblFooterStatus.Text = isClickThrough ?
                            "🖱️ Clic-Attraverso ATTIVO: i clic passano alle finestre sotto | Premi [Ctrl+Alt+X] per disattivare" :
                            "🔒 Trascina le schede per riordinarle | Click rotellina per chiudere | Trascina file/PDF per aprirli";
                    }
                }
                else if (mainTier == 2) // Finestra media (720 <= width < 980)
                {
                    if (lblTitle != null) lblTitle.Visible = false;

                    SetToolbarItem(btnToggleAffinity, isProtected ? "🛡️ Protetto" : "⚠️ Off", 88, 2);
                    SetToolbarItem(btnOpenFile, "📂 File", 65, 2);
                    SetToolbarItem(btnClickThrough, isClickThrough ? "🖱️ ON" : "🖱️ Clic", 72, 2);
                    SetToolbarItem(btnDarkMode, isForcedDark ? "🌙 ON" : "☀️ OFF", 72, 2);
                    SetToolbarItem(btnPanic, "🚨 Panic", 70, 2);
                    SetToolbarItem(btnToggleMenu, "▲ Barra", 68, 2);
                    SetToolbarItem(btnMiniMode, "🔍 Mini", 68, 2);

                    if (chkAlwaysOnTop != null) { chkAlwaysOnTop.Visible = true; chkAlwaysOnTop.Text = "📌 Top"; }
                    if (chkHideTaskbar != null) { chkHideTaskbar.Visible = true; chkHideTaskbar.Text = "👻"; }

                    if (pnlOpacity != null)
                    {
                        pnlOpacity.Width = 150;
                        if (lblOpacity != null) { lblOpacity.Visible = true; lblOpacity.Location = new Point(2, 10); lblOpacity.Font = fontOpacitySmall; }
                        if (tbOpacity != null) { tbOpacity.Size = new Size(72, 30); tbOpacity.Location = new Point(74, 6); }
                    }

                    if (lblFooterStatus != null)
                    {
                        lblFooterStatus.Visible = true;
                        lblFooterStatus.Text = isClickThrough ?
                            "🖱️ Clic-Attraverso ATTIVO [Ctrl+Alt+X]" :
                            "🔒 Schede Chrome-like | Trascina file/PDF";
                    }
                }
                else // Breakpoint 3 (480-719) & Breakpoint 4 (<480 fino a 320): solo icone
                {
                    bool compact = (mainTier == 3);
                    int btnWidth = compact ? 36 : 28;
                    int margin = compact ? 2 : 1;

                    if (lblTitle != null) lblTitle.Visible = false;

                    SetToolbarItem(btnToggleAffinity, isProtected ? "🛡️" : "⚠️", btnWidth, margin);
                    SetToolbarItem(btnOpenFile, "📂", btnWidth, margin);
                    SetToolbarItem(btnClickThrough, "🖱️", btnWidth, margin);
                    SetToolbarItem(btnDarkMode, isForcedDark ? "🌙" : "☀️", btnWidth, margin);
                    SetToolbarItem(btnPanic, "🚨", btnWidth, margin);
                    SetToolbarItem(btnToggleMenu, "▲", btnWidth, margin);
                    SetToolbarItem(btnMiniMode, "🔍", btnWidth, margin);

                    if (chkAlwaysOnTop != null) chkAlwaysOnTop.Visible = false;
                    if (chkHideTaskbar != null) chkHideTaskbar.Visible = false;

                    if (pnlOpacity != null)
                    {
                        pnlOpacity.Width = compact ? 110 : 85;
                        if (lblOpacity != null) lblOpacity.Visible = false;
                        if (tbOpacity != null)
                        {
                            tbOpacity.Size = new Size(compact ? 98 : 74, 30);
                            tbOpacity.Location = new Point(compact ? 6 : 5, 6);
                        }
                    }

                    if (lblFooterStatus != null) lblFooterStatus.Visible = false;
                }

                // Barra ridotta secondaria (MiniBar quando menu principale è nascosto)
                if (pnlMiniBar != null && lblMiniShortcuts != null)
                {
                    if (miniTier == 0)
                    {
                        lblMiniShortcuts.Visible = false;
                    }
                    else if (miniTier == 1)
                    {
                        lblMiniShortcuts.Visible = true;
                        lblMiniShortcuts.Text = "💡 [Ctrl+M] Barra | [Ctrl+Alt+Q] Panic | [Ctrl+Alt+P] Finestra";
                    }
                    else
                    {
                        lblMiniShortcuts.Visible = true;
                        lblMiniShortcuts.Text = "💡 [Ctrl+M] Barra | [Ctrl+Alt+Q] Panic | [Ctrl+Alt+P] Mostra/Nascondi | [Ctrl+Alt+X] Clic | [Ctrl+Shift+D] Dark | [Ctrl+Alt+0] 0%";
                    }
                }
            }
            finally
            {
                topPanel.ResumeLayout(true);
            }
        }

        private void BtnOpenFile_Click(object sender, EventArgs e)
        {
            OpenProtectedFileBrowser(FileBrowserMode.OpenMedia);
        }

        // ==============================================================================
        // BROWSER FILE INTERNO PROTETTO (Zero Esplora Risorse Windows, Protetto da Cattura)
        // ==============================================================================
        private void BuildProtectedFileBrowser()
        {
            pnlFileBrowser = new Panel();
            pnlFileBrowser.Dock = DockStyle.Fill;
            pnlFileBrowser.BackColor = Color.FromArgb(18, 18, 18);
            pnlFileBrowser.Visible = false;
            pnlFileBrowser.Padding = new Padding(6);

            // 1. Header
            Panel pnlHeader = new Panel();
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 34;
            pnlHeader.BackColor = Color.FromArgb(28, 28, 28);
            pnlHeader.Padding = new Padding(6, 4, 6, 4);

            lblBrowserTitle = new Label();
            lblBrowserTitle.Text = "📂 Seleziona File Protetto";
            lblBrowserTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblBrowserTitle.ForeColor = Color.FromArgb(0, 200, 255);
            lblBrowserTitle.Dock = DockStyle.Left;
            lblBrowserTitle.AutoSize = true;

            Button btnCloseBrowser = CreateToolbarButton("✕ Chiudi (ESC)", 105, 26, Color.FromArgb(95, 35, 35), "Torna alle schede (ESC)");
            btnCloseBrowser.Dock = DockStyle.Right;
            btnCloseBrowser.Click += (s, e) => { CloseProtectedFileBrowser(); };

            pnlHeader.Controls.Add(lblBrowserTitle);
            pnlHeader.Controls.Add(btnCloseBrowser);

            // 2. Barra accessi rapidi (Desktop, Documenti, Download, App, Drive/USB)
            flowBrowserPlaces = new FlowLayoutPanel();
            flowBrowserPlaces.Dock = DockStyle.Top;
            flowBrowserPlaces.AutoSize = true;
            flowBrowserPlaces.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flowBrowserPlaces.WrapContents = true;
            flowBrowserPlaces.BackColor = Color.FromArgb(24, 24, 24);
            flowBrowserPlaces.Padding = new Padding(4, 3, 4, 3);

            // 3. Barra percorso + filtro estensioni + ricerca live
            FlowLayoutPanel flowNav = new FlowLayoutPanel();
            flowNav.Dock = DockStyle.Top;
            flowNav.AutoSize = true;
            flowNav.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flowNav.WrapContents = true;
            flowNav.BackColor = Color.FromArgb(30, 30, 30);
            flowNav.Padding = new Padding(4, 4, 4, 4);

            Button btnBrowserUp = CreateToolbarButton("⬆ Su", 56, 26, Color.FromArgb(55, 55, 55), "Vai alla cartella superiore (Backspace)");
            btnBrowserUp.Click += (s, e) => { NavigateBrowserUp(); };

            txtBrowserPath = new TextBox();
            txtBrowserPath.Width = 280;
            txtBrowserPath.Height = 24;
            txtBrowserPath.BackColor = Color.FromArgb(18, 18, 18);
            txtBrowserPath.ForeColor = Color.White;
            txtBrowserPath.BorderStyle = BorderStyle.FixedSingle;
            txtBrowserPath.Font = new Font("Consolas", 9f);
            txtBrowserPath.Margin = new Padding(3, 3, 4, 2);
            txtBrowserPath.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter)
                {
                    NavigateBrowserTo(txtBrowserPath.Text.Trim());
                    e.SuppressKeyPress = true;
                }
            };

            cmbBrowserFilter = new ComboBox();
            cmbBrowserFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBrowserFilter.FlatStyle = FlatStyle.Flat;
            cmbBrowserFilter.BackColor = Color.FromArgb(45, 45, 45);
            cmbBrowserFilter.ForeColor = Color.White;
            cmbBrowserFilter.Font = new Font("Segoe UI", 8.5f);
            cmbBrowserFilter.Width = 170;
            cmbBrowserFilter.Margin = new Padding(2, 3, 4, 2);
            cmbBrowserFilter.Items.AddRange(new object[] {
                "File Supportati",
                "Solo Note (.txt/.md/.log)",
                "PDF & Documenti (.pdf/.html)",
                "Immagini (.png/.jpg/.webp)",
                "Tutti i file (*.*)"
            });
            cmbBrowserFilter.SelectedIndex = 0;
            cmbBrowserFilter.SelectedIndexChanged += (s, e) => {
                if (!isUpdatingBrowserFilters) RefreshBrowserFileList();
            };

            txtBrowserSearch = new TextBox();
            txtBrowserSearch.Width = 130;
            txtBrowserSearch.Height = 24;
            txtBrowserSearch.BackColor = Color.FromArgb(18, 18, 18);
            txtBrowserSearch.ForeColor = Color.LightCyan;
            txtBrowserSearch.BorderStyle = BorderStyle.FixedSingle;
            txtBrowserSearch.Font = new Font("Segoe UI", 8.5f);
            txtBrowserSearch.Margin = new Padding(2, 3, 2, 2);
            toolTip.SetToolTip(txtBrowserSearch, "Filtra i file nella cartella per nome");
            txtBrowserSearch.TextChanged += (s, e) => {
                if (!isUpdatingBrowserFilters) RefreshBrowserFileList();
            };

            flowNav.Controls.Add(btnBrowserUp);
            flowNav.Controls.Add(txtBrowserPath);
            flowNav.Controls.Add(cmbBrowserFilter);
            flowNav.Controls.Add(txtBrowserSearch);

            // 4. Barra nome file in modalità Salva
            pnlBrowserSaveRow = new Panel();
            pnlBrowserSaveRow.Dock = DockStyle.Bottom;
            pnlBrowserSaveRow.Height = 36;
            pnlBrowserSaveRow.BackColor = Color.FromArgb(26, 26, 26);
            pnlBrowserSaveRow.Padding = new Padding(6, 5, 6, 5);
            pnlBrowserSaveRow.Visible = false;

            Label lblSaveName = new Label();
            lblSaveName.Text = "Nome file:";
            lblSaveName.ForeColor = Color.Gainsboro;
            lblSaveName.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblSaveName.Dock = DockStyle.Left;
            lblSaveName.Width = 75;
            lblSaveName.TextAlign = ContentAlignment.MiddleLeft;

            txtBrowserSaveName = new TextBox();
            txtBrowserSaveName.Dock = DockStyle.Fill;
            txtBrowserSaveName.BackColor = Color.FromArgb(16, 16, 16);
            txtBrowserSaveName.ForeColor = Color.White;
            txtBrowserSaveName.BorderStyle = BorderStyle.FixedSingle;
            txtBrowserSaveName.Font = new Font("Consolas", 9.5f);
            txtBrowserSaveName.Text = "appunti_privateviewer.txt";
            txtBrowserSaveName.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter)
                {
                    ExecuteBrowserPrimaryAction();
                    e.SuppressKeyPress = true;
                }
            };

            pnlBrowserSaveRow.Controls.Add(txtBrowserSaveName);
            pnlBrowserSaveRow.Controls.Add(lblSaveName);

            // 5. Footer azioni e stato
            FlowLayoutPanel flowBottom = new FlowLayoutPanel();
            flowBottom.Dock = DockStyle.Bottom;
            flowBottom.AutoSize = true;
            flowBottom.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flowBottom.WrapContents = true;
            flowBottom.BackColor = Color.FromArgb(26, 26, 26);
            flowBottom.Padding = new Padding(4, 4, 4, 4);

            btnBrowserPrimaryAction = CreateToolbarButton("✅ Apri Selezionati", 145, 28, Color.FromArgb(30, 120, 60), "Conferma selezione");
            btnBrowserPrimaryAction.Click += (s, e) => { ExecuteBrowserPrimaryAction(); };

            btnBrowserSecondaryAction = CreateToolbarButton("📥 Carica in Note", 130, 28, Color.FromArgb(25, 100, 150), "Carica i file di testo selezionati dentro le Note");
            btnBrowserSecondaryAction.Click += (s, e) => { ExecuteBrowserPreloadToNotesAction(); };

            btnBrowserPreloadFolder = CreateToolbarButton("📁 Precarica Cartella", 145, 28, Color.FromArgb(35, 95, 155), "Precarica tutti i file di note (.txt/.md/.log) presenti in questa cartella");
            btnBrowserPreloadFolder.Visible = false;
            btnBrowserPreloadFolder.Click += (s, e) => { PreloadAllNotesFromCurrentBrowserDir(); };

            Button btnCancelBrowser = CreateToolbarButton("Annulla", 78, 28, Color.FromArgb(60, 60, 60), "Chiudi browser file interno (ESC)");
            btnCancelBrowser.Click += (s, e) => { CloseProtectedFileBrowser(); };

            lblBrowserStatus = new Label();
            lblBrowserStatus.Text = "";
            lblBrowserStatus.ForeColor = Color.Silver;
            lblBrowserStatus.Font = new Font("Segoe UI", 8.5f);
            lblBrowserStatus.AutoSize = true;
            lblBrowserStatus.Margin = new Padding(8, 7, 4, 4);

            flowBottom.Controls.Add(btnBrowserPrimaryAction);
            flowBottom.Controls.Add(btnBrowserSecondaryAction);
            flowBottom.Controls.Add(btnBrowserPreloadFolder);
            flowBottom.Controls.Add(btnCancelBrowser);
            flowBottom.Controls.Add(lblBrowserStatus);

            // 6. Lista centrale file e cartelle
            lvBrowserFiles = new ListView();
            lvBrowserFiles.Dock = DockStyle.Fill;
            lvBrowserFiles.View = View.Details;
            lvBrowserFiles.FullRowSelect = true;
            lvBrowserFiles.MultiSelect = true;
            lvBrowserFiles.HideSelection = false;
            lvBrowserFiles.BackColor = Color.FromArgb(16, 16, 16);
            lvBrowserFiles.ForeColor = Color.FromArgb(230, 230, 230);
            lvBrowserFiles.BorderStyle = BorderStyle.None;
            lvBrowserFiles.Font = new Font("Segoe UI", 9f);
            lvBrowserFiles.Columns.Add("Nome", 290);
            lvBrowserFiles.Columns.Add("Tipo", 90);
            lvBrowserFiles.Columns.Add("Dimensione", 90);

            lvBrowserFiles.DoubleClick += (s, e) => { ActivateSelectedBrowserItem(); };
            lvBrowserFiles.SelectedIndexChanged += (s, e) => {
                if (currentBrowserMode == FileBrowserMode.SaveNote && lvBrowserFiles.SelectedItems.Count == 1)
                {
                    BrowserItemInfo info = lvBrowserFiles.SelectedItems[0].Tag as BrowserItemInfo;
                    if (info != null && !info.IsDirectory)
                    {
                        txtBrowserSaveName.Text = Path.GetFileName(info.FullPath);
                    }
                }
            };
            lvBrowserFiles.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter)
                {
                    ActivateSelectedBrowserItem();
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Back)
                {
                    NavigateBrowserUp();
                    e.SuppressKeyPress = true;
                }
            };

            // Ordine Dock WinForms: Fill per primo, poi Bottom, poi Top (dal basso verso l'alto)
            pnlFileBrowser.Controls.Add(lvBrowserFiles);
            pnlFileBrowser.Controls.Add(pnlBrowserSaveRow);
            pnlFileBrowser.Controls.Add(flowBottom);
            pnlFileBrowser.Controls.Add(flowNav);
            pnlFileBrowser.Controls.Add(flowBrowserPlaces);
            pnlFileBrowser.Controls.Add(pnlHeader);
        }

        private void OpenProtectedFileBrowser(FileBrowserMode mode)
        {
            if (pnlFileBrowser == null) return;
            currentBrowserMode = mode;
            isUpdatingBrowserFilters = true;
            try
            {
                txtBrowserSearch.Text = "";
                if (mode == FileBrowserMode.OpenMedia)
                {
                    lblBrowserTitle.Text = "📂 Apri File / PDF (Protetto da Cattura)";
                    cmbBrowserFilter.SelectedIndex = 0;
                    lvBrowserFiles.MultiSelect = true;
                    pnlBrowserSaveRow.Visible = false;
                    btnBrowserPrimaryAction.Text = "✅ Apri Selezionati";
                    btnBrowserSecondaryAction.Visible = true;
                    btnBrowserPreloadFolder.Visible = false;
                }
                else if (mode == FileBrowserMode.PreloadNotes)
                {
                    lblBrowserTitle.Text = "📥 Precarica Note in Memoria (Zero Esplora Risorse)";
                    cmbBrowserFilter.SelectedIndex = 1;
                    lvBrowserFiles.MultiSelect = true;
                    pnlBrowserSaveRow.Visible = false;
                    btnBrowserPrimaryAction.Text = "📥 Precarica Selezionate";
                    btnBrowserSecondaryAction.Visible = false;
                    btnBrowserPreloadFolder.Visible = true;
                }
                else
                {
                    lblBrowserTitle.Text = "💾 Salva Nota su File (Browser Interno)";
                    cmbBrowserFilter.SelectedIndex = 1;
                    lvBrowserFiles.MultiSelect = false;
                    pnlBrowserSaveRow.Visible = true;
                    string defaultTitle = "appunti_privateviewer.txt";
                    if (activeNoteIndex >= 0 && activeNoteIndex < loadedNotes.Count && !string.IsNullOrEmpty(loadedNotes[activeNoteIndex].SourcePath))
                    {
                        defaultTitle = Path.GetFileName(loadedNotes[activeNoteIndex].SourcePath);
                    }
                    txtBrowserSaveName.Text = defaultTitle;
                    btnBrowserPrimaryAction.Text = "💾 Salva Qui";
                    btnBrowserSecondaryAction.Visible = false;
                    btnBrowserPreloadFolder.Visible = false;
                }
            }
            finally
            {
                isUpdatingBrowserFilters = false;
            }

            PopulateBrowserPlaces();

            string startDir = (mode == FileBrowserMode.OpenMedia ? lastMediaBrowserDir : lastNotesBrowserDir);
            if (string.IsNullOrEmpty(startDir) || !Directory.Exists(startDir))
            {
                startDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!Directory.Exists(startDir))
                {
                    startDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                }
            }
            NavigateBrowserTo(startDir);

            pnlFileBrowser.Visible = true;
            pnlFileBrowser.BringToFront();
            lvBrowserFiles.Focus();
        }

        private void CloseProtectedFileBrowser()
        {
            if (pnlFileBrowser != null)
            {
                pnlFileBrowser.Visible = false;
            }
        }

        private void AddBrowserPlaceButton(string label, string dirPath, string tip)
        {
            if (string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath)) return;
            Button btn = CreateToolbarButton(label, Math.Max(68, label.Length * 7 + 16), 24, Color.FromArgb(42, 42, 42), tip);
            btn.Font = fontOpacitySmall;
            btn.Click += (s, e) => { NavigateBrowserTo(dirPath); };
            flowBrowserPlaces.Controls.Add(btn);
        }

        private void PopulateBrowserPlaces()
        {
            flowBrowserPlaces.SuspendLayout();
            try
            {
                while (flowBrowserPlaces.Controls.Count > 0)
                {
                    Control c = flowBrowserPlaces.Controls[0];
                    flowBrowserPlaces.Controls.RemoveAt(0);
                    c.Dispose();
                }

                AddBrowserPlaceButton("🏠 App", AppDomain.CurrentDomain.BaseDirectory, "Cartella dell'applicazione / chiavetta USB");
                AddBrowserPlaceButton("🖥️ Desktop", Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Desktop");
                AddBrowserPlaceButton("📄 Documenti", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Documenti");
                string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                AddBrowserPlaceButton("⬇️ Download", downloads, "Cartella Download");

                try
                {
                    foreach (DriveInfo drive in DriveInfo.GetDrives())
                    {
                        if (drive.IsReady)
                        {
                            string shortName = drive.Name.TrimEnd('\\');
                            string icon = drive.DriveType == DriveType.Removable ? "🔌 " : "💾 ";
                            AddBrowserPlaceButton(icon + shortName, drive.RootDirectory.FullName, "Unità " + drive.Name);
                        }
                    }
                }
                catch { }
            }
            finally
            {
                flowBrowserPlaces.ResumeLayout(true);
            }
        }

        private void NavigateBrowserUp()
        {
            if (string.IsNullOrEmpty(currentBrowserDir)) return;
            try
            {
                DirectoryInfo parent = Directory.GetParent(currentBrowserDir.TrimEnd('\\'));
                if (parent != null && Directory.Exists(parent.FullName))
                {
                    NavigateBrowserTo(parent.FullName);
                }
            }
            catch { }
        }

        private void NavigateBrowserTo(string dirPath)
        {
            if (string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath))
            {
                lblBrowserStatus.Text = "⚠️ Percorso non trovato o non accessibile.";
                return;
            }
            currentBrowserDir = Path.GetFullPath(dirPath);
            if (currentBrowserMode == FileBrowserMode.OpenMedia) lastMediaBrowserDir = currentBrowserDir;
            else lastNotesBrowserDir = currentBrowserDir;
            txtBrowserPath.Text = currentBrowserDir;
            RefreshBrowserFileList();
        }

        private bool MatchesBrowserFilter(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            int idx = cmbBrowserFilter.SelectedIndex;
            if (idx == 1) return IsNoteTextFile(filePath);
            if (idx == 2) return ext == ".pdf" || ext == ".html" || ext == ".htm" || ext == ".txt" || ext == ".md";
            if (idx == 3) return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp" || ext == ".svg" || ext == ".bmp" || ext == ".gif";
            if (idx == 4) return true;
            return IsNoteTextFile(filePath) || ext == ".pdf" || ext == ".html" || ext == ".htm" ||
                   ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp" || ext == ".svg" || ext == ".gif";
        }

        private string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#") + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.##") + " MB";
        }

        private void RefreshBrowserFileList()
        {
            if (string.IsNullOrEmpty(currentBrowserDir) || !Directory.Exists(currentBrowserDir)) return;
            string search = txtBrowserSearch != null ? txtBrowserSearch.Text.Trim().ToLowerInvariant() : "";

            lvBrowserFiles.BeginUpdate();
            try
            {
                lvBrowserFiles.Items.Clear();
                int dirCount = 0;
                int fileCount = 0;

                string[] dirs = Directory.GetDirectories(currentBrowserDir);
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                foreach (string d in dirs)
                {
                    string name = Path.GetFileName(d);
                    if (!string.IsNullOrEmpty(search) && !name.ToLowerInvariant().Contains(search)) continue;
                    ListViewItem item = new ListViewItem("📁 " + name);
                    item.ForeColor = Color.FromArgb(255, 215, 110);
                    item.SubItems.Add("Cartella");
                    item.SubItems.Add("");
                    item.Tag = new BrowserItemInfo { FullPath = d, IsDirectory = true };
                    lvBrowserFiles.Items.Add(item);
                    dirCount++;
                }

                string[] files = Directory.GetFiles(currentBrowserDir);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string f in files)
                {
                    if (!MatchesBrowserFilter(f)) continue;
                    string name = Path.GetFileName(f);
                    if (!string.IsNullOrEmpty(search) && !name.ToLowerInvariant().Contains(search)) continue;
                    string ext = Path.GetExtension(f).ToUpperInvariant();
                    string icon = IsNoteTextFile(f) ? "📝 " : (ext == ".PDF" ? "📕 " : (ext == ".PNG" || ext == ".JPG" || ext == ".JPEG" || ext == ".WEBP" ? "🖼️ " : "📄 "));
                    string sizeText = "";
                    try { sizeText = FormatFileSize(new FileInfo(f).Length); } catch { }

                    ListViewItem item = new ListViewItem(icon + name);
                    item.SubItems.Add(string.IsNullOrEmpty(ext) ? "File" : ext.TrimStart('.'));
                    item.SubItems.Add(sizeText);
                    item.Tag = new BrowserItemInfo { FullPath = f, IsDirectory = false };
                    lvBrowserFiles.Items.Add(item);
                    fileCount++;
                }

                lblBrowserStatus.Text = string.Format("{0} cartelle, {1} file", dirCount, fileCount);
            }
            catch (Exception ex)
            {
                lblBrowserStatus.Text = "⚠️ Accesso limitato: " + ex.Message;
            }
            finally
            {
                lvBrowserFiles.EndUpdate();
            }
        }

        private List<string> GetSelectedBrowserFilePaths()
        {
            List<string> paths = new List<string>();
            foreach (ListViewItem item in lvBrowserFiles.SelectedItems)
            {
                BrowserItemInfo info = item.Tag as BrowserItemInfo;
                if (info != null && !info.IsDirectory)
                {
                    paths.Add(info.FullPath);
                }
            }
            return paths;
        }

        private void ActivateSelectedBrowserItem()
        {
            if (lvBrowserFiles.SelectedItems.Count == 0) return;
            BrowserItemInfo info = lvBrowserFiles.SelectedItems[0].Tag as BrowserItemInfo;
            if (info == null) return;
            if (info.IsDirectory)
            {
                NavigateBrowserTo(info.FullPath);
            }
            else
            {
                ExecuteBrowserPrimaryAction();
            }
        }

        private void ExecuteBrowserPrimaryAction()
        {
            if (currentBrowserMode == FileBrowserMode.SaveNote)
            {
                if (string.IsNullOrEmpty(currentBrowserDir) || !Directory.Exists(currentBrowserDir)) return;
                string fileName = txtBrowserSaveName.Text.Trim();
                if (string.IsNullOrEmpty(fileName)) fileName = "appunti_privateviewer.txt";
                if (!Path.HasExtension(fileName)) fileName += ".txt";
                string fullPath = Path.Combine(currentBrowserDir, fileName);
                try
                {
                    File.WriteAllText(fullPath, txtNotes.Text, System.Text.Encoding.UTF8);
                    if (activeNoteIndex >= 0 && activeNoteIndex < loadedNotes.Count && !loadedNotes[activeNoteIndex].IsBuiltIn)
                    {
                        loadedNotes[activeNoteIndex].SourcePath = fullPath;
                        loadedNotes[activeNoteIndex].Title = "📄 " + Path.GetFileName(fullPath);
                        RefreshNotesComboBox();
                    }
                    CloseProtectedFileBrowser();
                }
                catch (Exception ex)
                {
                    lblBrowserStatus.Text = "⚠️ Errore salvataggio: " + ex.Message;
                }
                return;
            }

            List<string> selectedFiles = GetSelectedBrowserFilePaths();
            if (selectedFiles.Count == 0)
            {
                // Se è selezionata una sola cartella, aprila
                if (lvBrowserFiles.SelectedItems.Count == 1)
                {
                    BrowserItemInfo info = lvBrowserFiles.SelectedItems[0].Tag as BrowserItemInfo;
                    if (info != null && info.IsDirectory) { NavigateBrowserTo(info.FullPath); return; }
                }
                lblBrowserStatus.Text = "Seleziona almeno un file.";
                return;
            }

            if (currentBrowserMode == FileBrowserMode.OpenMedia)
            {
                foreach (string f in selectedFiles)
                {
                    AddNewBrowserTab(new Uri(f).AbsoluteUri);
                }
                CloseProtectedFileBrowser();
            }
            else if (currentBrowserMode == FileBrowserMode.PreloadNotes)
            {
                PreloadNoteFilesAndClose(selectedFiles);
            }
        }

        private void ExecuteBrowserPreloadToNotesAction()
        {
            List<string> selectedFiles = GetSelectedBrowserFilePaths();
            if (selectedFiles.Count == 0)
            {
                lblBrowserStatus.Text = "Seleziona almeno un file di testo.";
                return;
            }
            PreloadNoteFilesAndClose(selectedFiles);
        }

        private void PreloadAllNotesFromCurrentBrowserDir()
        {
            if (string.IsNullOrEmpty(currentBrowserDir) || !Directory.Exists(currentBrowserDir)) return;
            List<string> noteFiles = new List<string>();
            try
            {
                string[] files = Directory.GetFiles(currentBrowserDir);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string f in files)
                {
                    if (IsNoteTextFile(f)) noteFiles.Add(f);
                }
            }
            catch { }

            if (noteFiles.Count == 0)
            {
                lblBrowserStatus.Text = "Nessun file .txt/.md/.log trovato in questa cartella.";
                return;
            }
            PreloadNoteFilesAndClose(noteFiles);
        }

        private void PreloadNoteFilesAndClose(List<string> paths)
        {
            int count = 0;
            foreach (string p in paths)
            {
                if (PreloadNoteFile(p, true)) count++;
            }
            if (count > 0)
            {
                CloseProtectedFileBrowser();
                if (tabNotes != null) tabControl.SelectedTab = tabNotes;
            }
            else
            {
                lblBrowserStatus.Text = "⚠️ Impossibile leggere i file selezionati.";
            }
        }

        // ==============================================================================
        // GESTIONE LIBRERIA NOTE PRECARICATE IN RAM & RICERCA RAPIDA
        // ==============================================================================
        private static bool IsNoteTextFile(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".txt" || ext == ".md" || ext == ".log" || ext == ".csv" ||
                   ext == ".json" || ext == ".ini" || ext == ".cfg" || ext == ".xml" ||
                   ext == ".yaml" || ext == ".yml" || ext == ".cs" || ext == ".py";
        }

        private void RefreshNotesComboBox()
        {
            if (cmbLoadedNotes == null) return;
            isUpdatingNoteUI = true;
            try
            {
                cmbLoadedNotes.Items.Clear();
                foreach (NoteEntry entry in loadedNotes)
                {
                    cmbLoadedNotes.Items.Add(entry.Title);
                }
                if (activeNoteIndex >= 0 && activeNoteIndex < cmbLoadedNotes.Items.Count)
                {
                    cmbLoadedNotes.SelectedIndex = activeNoteIndex;
                }
                if (btnRemoveNote != null)
                {
                    btnRemoveNote.Enabled = (activeNoteIndex > 0 && activeNoteIndex < loadedNotes.Count && !loadedNotes[activeNoteIndex].IsBuiltIn);
                }
                if (tabNotes != null)
                {
                    tabNotes.Text = loadedNotes.Count > 1
                        ? string.Format("📝 Note ({0})", loadedNotes.Count)
                        : "📝 Note & Scorciatoie";
                }
            }
            finally
            {
                isUpdatingNoteUI = false;
            }
        }

        private void SwitchToNote(int index)
        {
            if (index < 0 || index >= loadedNotes.Count) return;
            if (activeNoteIndex >= 0 && activeNoteIndex < loadedNotes.Count)
            {
                loadedNotes[activeNoteIndex].Content = txtNotes.Text;
            }
            activeNoteIndex = index;
            lastNoteSearchIndex = 0;

            isUpdatingNoteUI = true;
            try
            {
                txtNotes.Text = loadedNotes[activeNoteIndex].Content ?? "";
                txtNotes.SelectionStart = 0;
                txtNotes.SelectionLength = 0;
            }
            finally
            {
                isUpdatingNoteUI = false;
            }
            RefreshNotesComboBox();
        }

        private void CreateBlankNote()
        {
            customNoteCounter++;
            loadedNotes.Add(new NoteEntry {
                Title = "📝 Nota " + customNoteCounter,
                Content = "",
                SourcePath = null,
                IsBuiltIn = false
            });
            SwitchToNote(loadedNotes.Count - 1);
            txtNotes.Focus();
        }

        private void RemoveActiveNote()
        {
            if (activeNoteIndex <= 0 || activeNoteIndex >= loadedNotes.Count) return;
            if (loadedNotes[activeNoteIndex].IsBuiltIn) return;
            loadedNotes.RemoveAt(activeNoteIndex);
            int nextIndex = Math.Min(activeNoteIndex, loadedNotes.Count - 1);
            activeNoteIndex = -1; // Evita di sovrascrivere la nota eliminata in SwitchToNote
            SwitchToNote(Math.Max(0, nextIndex));
        }

        private bool PreloadNoteFile(string filePath, bool switchToIt)
        {
            try
            {
                if (!File.Exists(filePath)) return false;
                FileInfo fi = new FileInfo(filePath);
                if (fi.Length > 5 * 1024 * 1024) return false; // Limite sicurezza 5 MB per file di testo

                string content = NormalizeLineEndings(File.ReadAllText(filePath, System.Text.Encoding.UTF8));
                string title = "📄 " + Path.GetFileName(filePath);

                for (int i = 0; i < loadedNotes.Count; i++)
                {
                    if (!string.IsNullOrEmpty(loadedNotes[i].SourcePath) &&
                        string.Equals(loadedNotes[i].SourcePath, filePath, StringComparison.OrdinalIgnoreCase))
                    {
                        loadedNotes[i].Content = content;
                        if (switchToIt) SwitchToNote(i);
                        else RefreshNotesComboBox();
                        return true;
                    }
                }

                loadedNotes.Add(new NoteEntry {
                    Title = title,
                    Content = content,
                    SourcePath = filePath,
                    IsBuiltIn = false
                });
                if (switchToIt)
                {
                    SwitchToNote(loadedNotes.Count - 1);
                }
                else
                {
                    RefreshNotesComboBox();
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void AutoPreloadAdjacentNotesFolder()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidateDirs = new string[] {
                    Path.Combine(baseDir, "Note"),
                    Path.Combine(baseDir, "Notes")
                };
                foreach (string dir in candidateDirs)
                {
                    if (Directory.Exists(dir))
                    {
                        string[] files = Directory.GetFiles(dir);
                        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                        foreach (string f in files)
                        {
                            if (IsNoteTextFile(f))
                            {
                                PreloadNoteFile(f, false);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private bool IsStaticNonBrowserTab(TabPage tab)
        {
            return tab == tabNotes || tab == tabAppunti || tab == tabAddButton;
        }

        private FlowLayoutPanel CreateNotesToolbar()
        {
            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.WrapContents = true;
            toolbar.AutoSize = true;
            toolbar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            toolbar.MinimumSize = new Size(0, 34);
            toolbar.BackColor = Color.FromArgb(30, 30, 30);
            toolbar.Padding = new Padding(4, 3, 4, 3);
            return toolbar;
        }

        private TextBox CreateNotesTextBox(string initialText)
        {
            TextBox tb = new TextBox();
            tb.Multiline = true;
            tb.ScrollBars = ScrollBars.Both;
            tb.Dock = DockStyle.Fill;
            tb.BackColor = Color.FromArgb(16, 16, 16);
            tb.ForeColor = Color.FromArgb(220, 220, 220);
            tb.Font = new Font("Consolas", 10);
            tb.BorderStyle = BorderStyle.None;
            tb.Text = initialText;
            return tb;
        }

        private TextBox CreateNoteSearchBox(string tip, Action onSearch)
        {
            TextBox tb = new TextBox();
            tb.Width = 115;
            tb.Height = 24;
            tb.BackColor = Color.FromArgb(20, 20, 20);
            tb.ForeColor = Color.White;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = new Font("Segoe UI", 8.5f);
            tb.Margin = new Padding(8, 3, 2, 2);
            toolTip.SetToolTip(tb, tip);
            tb.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter)
                {
                    if (onSearch != null) onSearch();
                    e.SuppressKeyPress = true;
                }
            };
            return tb;
        }

        private static string NormalizeLineEndings(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
        }

        private void FindNextInTextBox(TextBox targetBox, string query, ref int lastIndex)
        {
            if (targetBox == null || string.IsNullOrEmpty(query)) return;
            string text = targetBox.Text;
            if (string.IsNullOrEmpty(text)) return;

            int start = Math.Max(0, Math.Min(lastIndex, text.Length));
            int found = text.IndexOf(query, start, StringComparison.OrdinalIgnoreCase);
            if (found < 0 && start > 0)
            {
                found = text.IndexOf(query, 0, StringComparison.OrdinalIgnoreCase);
            }
            if (found >= 0)
            {
                targetBox.Focus();
                targetBox.Select(found, query.Length);
                targetBox.ScrollToCaret();
                lastIndex = found + query.Length;
            }
        }

        private static Task<CoreWebView2Environment> GetSharedEnvAsync()
        {
            lock (envLock)
            {
                if (envInitTask == null)
                {
                    envInitTask = InitEnvironmentAsync();
                }
                return envInitTask;
            }
        }

        private static async Task<CoreWebView2Environment> InitEnvironmentAsync()
        {
            // Crea una cartella di sessione volatile e temporanea dedicata a questa singola esecuzione
            string tempRoot = Path.GetTempPath();
            string sessionFolder = Path.Combine(tempRoot, "PV_TempSession_" + Process.GetCurrentProcess().Id + "_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(sessionFolder);
            activeSessionFolder = sessionFolder;

            Exception primaryEx = null;
            CoreWebView2Environment env = null;
            try
            {
                env = await CoreWebView2Environment.CreateAsync(null, sessionFolder, null);
            }
            catch (Exception ex)
            {
                primaryEx = ex;
            }

            if (primaryEx != null)
            {
                // Fallback sicuro con ID di processo
                string fallbackFolder = Path.Combine(tempRoot, "PV_TempSession_Fallback_" + Process.GetCurrentProcess().Id);
                Directory.CreateDirectory(fallbackFolder);
                activeSessionFolder = fallbackFolder;
                env = await CoreWebView2Environment.CreateAsync(null, fallbackFolder, null);
            }

            return env;
        }

        // ==============================================================================
        // AGGIUNTA SCHEDE BROWSER (Inserite prima del pulsante permanente [+])
        // ==============================================================================
        public void AddNewBrowserTab(string initialUrl)
        {
            AddNewBrowserTab(initialUrl, true);
        }

        public async void AddNewBrowserTab(string initialUrl, bool selectTab)
        {
            TabPage tabPage = new TabPage("🌐 Scheda " + tabCounter++);
            tabPage.BackColor = Color.FromArgb(20, 20, 20);

            // Barra di navigazione responsive con TableLayoutPanel
            TableLayoutPanel navTable = new TableLayoutPanel();
            navTable.Dock = DockStyle.Top;
            navTable.Height = 36;
            navTable.BackColor = Color.FromArgb(30, 30, 30);
            navTable.Padding = new Padding(2);
            navTable.ColumnCount = 7;
            navTable.RowCount = 1;

            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32)); // Back
            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32)); // Forward
            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32)); // Reload
            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32)); // Home
            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // URL Box
            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42)); // Go
            navTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36)); // Close Tab

            Button btnBack = CreateNavButton("◀", "Indietro (Alt+Freccia Sinistra)");
            btnBack.Enabled = false;

            Button btnForward = CreateNavButton("▶", "Avanti (Alt+Freccia Destra)");
            btnForward.Enabled = false;

            Button btnReload = CreateNavButton("🔄", "Ricarica (F5)");
            Button btnHome = CreateNavButton("🏠", "Pagina iniziale (Google)");

            TextBox txtUrl = new TextBox();
            txtUrl.Text = initialUrl;
            txtUrl.Font = new Font("Segoe UI", 9.5f);
            txtUrl.Dock = DockStyle.Fill;
            txtUrl.BackColor = Color.FromArgb(20, 20, 20);
            txtUrl.ForeColor = Color.White;
            txtUrl.BorderStyle = BorderStyle.FixedSingle;
            txtUrl.Margin = new Padding(4, 5, 4, 3);
            txtUrl.Click += (s, e) => { txtUrl.SelectAll(); };

            Button btnGo = new Button();
            btnGo.Text = "➔";
            btnGo.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnGo.FlatStyle = FlatStyle.Flat;
            btnGo.FlatAppearance.BorderSize = 0;
            btnGo.ForeColor = Color.White;
            btnGo.BackColor = Color.FromArgb(0, 122, 204);
            btnGo.Dock = DockStyle.Fill;
            btnGo.Margin = new Padding(2);
            btnGo.Cursor = Cursors.Hand;
            toolTip.SetToolTip(btnGo, "Naviga o cerca su Google (Invio)");

            Button btnCloseTab = new Button();
            btnCloseTab.Text = "✕";
            btnCloseTab.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnCloseTab.FlatStyle = FlatStyle.Flat;
            btnCloseTab.FlatAppearance.BorderSize = 0;
            btnCloseTab.ForeColor = Color.LightGray;
            btnCloseTab.BackColor = Color.FromArgb(65, 30, 30);
            btnCloseTab.Dock = DockStyle.Fill;
            btnCloseTab.Margin = new Padding(2);
            btnCloseTab.Cursor = Cursors.Hand;
            toolTip.SetToolTip(btnCloseTab, "Chiudi questa scheda (Ctrl + W o rotellina)");

            navTable.Controls.Add(btnBack, 0, 0);
            navTable.Controls.Add(btnForward, 1, 0);
            navTable.Controls.Add(btnReload, 2, 0);
            navTable.Controls.Add(btnHome, 3, 0);
            navTable.Controls.Add(txtUrl, 4, 0);
            navTable.Controls.Add(btnGo, 5, 0);
            navTable.Controls.Add(btnCloseTab, 6, 0);

            WebView2 webView = new WebView2();
            webView.Dock = DockStyle.Fill;
            webView.DefaultBackgroundColor = Color.FromArgb(20, 20, 20);

            bool isTabLoading = false;

            Action executeNavigate = () => {
                string q = txtUrl.Text.Trim();
                if (string.IsNullOrEmpty(q)) return;
                if (q.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    q.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    q.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    try { webView.CoreWebView2.Navigate(q); } catch { }
                }
                else if (!q.Contains(" ") && (q.Contains(".") || q.StartsWith("localhost", StringComparison.OrdinalIgnoreCase)))
                {
                    try { webView.CoreWebView2.Navigate("https://" + q); } catch { }
                }
                else
                {
                    try { webView.CoreWebView2.Navigate("https://www.google.com/search?q=" + Uri.EscapeDataString(q)); } catch { }
                }
            };

            txtUrl.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter)
                {
                    executeNavigate();
                    e.SuppressKeyPress = true;
                }
            };
            btnGo.Click += (s, e) => { executeNavigate(); };

            btnBack.Click += (s, e) => { if (webView.CanGoBack) webView.GoBack(); };
            btnForward.Click += (s, e) => { if (webView.CanGoForward) webView.GoForward(); };
            btnHome.Click += (s, e) => { if (webView.CoreWebView2 != null) webView.CoreWebView2.Navigate("https://www.google.com"); };
            btnReload.Click += (s, e) => {
                if (webView.CoreWebView2 != null)
                {
                    if (isTabLoading) webView.Stop();
                    else webView.Reload();
                }
            };

            btnCloseTab.Click += (s, e) => { CloseBrowserTab(tabPage); };

            tabPage.Controls.Add(webView);
            tabPage.Controls.Add(navTable);

            // Inserisci prima della scheda permanente [+]
            int insertIndex = tabControl.TabPages.IndexOf(tabAddButton);
            if (insertIndex >= 0)
            {
                tabControl.TabPages.Insert(insertIndex, tabPage);
            }
            else
            {
                tabControl.TabPages.Add(tabPage);
            }
            if (selectTab)
            {
                tabControl.SelectedTab = tabPage;
            }

            try
            {
                await wvInitSemaphore.WaitAsync();
                try
                {
                    sharedEnv = await GetSharedEnvAsync();
                    await webView.EnsureCoreWebView2Async(sharedEnv);
                }
                finally
                {
                    wvInitSemaphore.Release();
                }

                webView.NavigationStarting += (s, e) => {
                    isTabLoading = true;
                    btnReload.Text = "✕";
                };

                webView.NavigationCompleted += (s, e) => {
                    isTabLoading = false;
                    btnReload.Text = "🔄";
                    btnBack.Enabled = webView.CanGoBack;
                    btnBack.ForeColor = btnBack.Enabled ? Color.White : Color.Gray;
                    btnForward.Enabled = webView.CanGoForward;
                    btnForward.ForeColor = btnForward.Enabled ? Color.White : Color.Gray;

                    if (isForcedDark)
                    {
                        ApplyDarkModeToTab(webView, true);
                    }
                };

                webView.SourceChanged += (s, e) => {
                    if (webView.Source != null && !txtUrl.Focused)
                    {
                        txtUrl.Text = webView.Source.ToString();
                    }
                };

                webView.KeyDown += (s, e) => {
                    bool ctrl = (Control.ModifierKeys & Keys.Control) == Keys.Control;
                    bool shift = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
                    bool alt = (Control.ModifierKeys & Keys.Alt) == Keys.Alt;

                    if (HandleShortcutKey(e.KeyCode, ctrl, shift, alt, true))
                    {
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                    }
                };

                if (webView.CoreWebView2 != null)
                {
                    // Disattiva salvataggio password, autofill e telemetria
                    webView.CoreWebView2.Settings.IsPasswordAutosaveEnabled = false;
                    webView.CoreWebView2.Settings.IsGeneralAutofillEnabled = false;

                    // Blocco Ad & Tracker integrato a livello di richiesta di rete (HTTP 204 No Content)
                    webView.CoreWebView2.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
                    webView.CoreWebView2.WebResourceRequested += (s, args) => {
                        try
                        {
                            if (IsAdOrTrackerUrl(args.Request.Uri))
                            {
                                args.Response = sharedEnv.CreateWebResourceResponse(new MemoryStream(), 204, "No Content", "");
                            }
                        }
                        catch { }
                    };

                    // Script DOM globale per catturare Boss Key (ESC), Panic Exit, Clic-Attraverso, DarkMode e Opacità ovunque nella pagina
                    await webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(@"
                        window.addEventListener('keydown', function(e) {
                            if (e.key === 'Escape' || e.keyCode === 27) {
                                window.chrome.webview.postMessage('BOSS_KEY_ESC');
                            } else if (e.ctrlKey && (e.altKey || e.shiftKey) && (e.key === 'q' || e.key === 'Q' || e.keyCode === 81)) {
                                window.chrome.webview.postMessage('PANIC_EXIT');
                            } else if (e.ctrlKey && (e.altKey || e.shiftKey) && (e.key === 'x' || e.key === 'X' || e.keyCode === 88)) {
                                window.chrome.webview.postMessage('TOGGLE_CLICKTHROUGH');
                            } else if (e.ctrlKey && e.shiftKey && (e.key === 'd' || e.key === 'D' || e.keyCode === 68)) {
                                window.chrome.webview.postMessage('TOGGLE_DARKMODE');
                            } else if (e.ctrlKey && (e.altKey || e.shiftKey) && (e.key === '0' || e.keyCode === 48 || e.keyCode === 96)) {
                                window.chrome.webview.postMessage('OPACITY_ZERO');
                            } else if (e.ctrlKey && (e.altKey || e.shiftKey) && (e.key === '9' || e.keyCode === 57 || e.keyCode === 105)) {
                                window.chrome.webview.postMessage('OPACITY_FULL');
                            } else if (e.ctrlKey && (e.altKey || e.shiftKey) && (e.key === 'p' || e.key === 'P' || e.keyCode === 80)) {
                                window.chrome.webview.postMessage('TOGGLE_SHOW');
                            } else if (e.ctrlKey && !e.altKey && !e.shiftKey && (e.key === 'o' || e.key === 'O' || e.keyCode === 79)) {
                                e.preventDefault();
                                window.chrome.webview.postMessage('OPEN_PROTECTED_FILE');
                            }
                        }, true);
                    ");

                    webView.CoreWebView2.WebMessageReceived += (s, args) => {
                        try
                        {
                            string msg = args.TryGetWebMessageAsString();
                            this.BeginInvoke((Action)(() => DispatchWebViewShortcutMessage(msg)));
                        }
                        catch { }
                    };

                    // Apri link esterni o target="_blank" in nuove schede anziché bloccare o crashare
                    webView.CoreWebView2.NewWindowRequested += (s, args) => {
                        args.Handled = true;
                        if (!string.IsNullOrEmpty(args.Uri))
                        {
                            this.BeginInvoke((Action)(() => AddNewBrowserTab(args.Uri)));
                        }
                    };

                    webView.CoreWebView2.DocumentTitleChanged += (s, e) => {
                        string title = webView.CoreWebView2.DocumentTitle;
                        if (!string.IsNullOrWhiteSpace(title))
                        {
                            if (title.Length > 20) title = title.Substring(0, 17) + "...";
                            tabPage.Text = "🌐 " + title;
                        }
                    };
                    webView.CoreWebView2.Navigate(initialUrl);
                }
            }
            catch (Exception ex)
            {
                // Nessun popup rumoroso a schermo intero: mostra un messaggio sobrio direttamente nella scheda
                Label lblErr = new Label();
                lblErr.Dock = DockStyle.Fill;
                lblErr.BackColor = Color.FromArgb(20, 20, 20);
                lblErr.ForeColor = Color.OrangeRed;
                lblErr.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                lblErr.TextAlign = ContentAlignment.MiddleCenter;
                lblErr.Text = "⚠️ Impossibile inizializzare WebView2 su questo PC.\r\n" + ex.Message;
                tabPage.Controls.Add(lblErr);
                lblErr.BringToFront();
            }
        }

        public void CloseBrowserTab(TabPage tab)
        {
            if (IsStaticNonBrowserTab(tab)) return;

            WebView2 wv = null;
            foreach (Control c in tab.Controls)
            {
                if (c is WebView2) { wv = (WebView2)c; break; }
            }

            tabControl.TabPages.Remove(tab);
            if (wv != null) { try { wv.Dispose(); } catch { } }
            try { tab.Dispose(); } catch { }

            int browserCount = 0;
            foreach (TabPage t in tabControl.TabPages)
            {
                if (!IsStaticNonBrowserTab(t)) browserCount++;
            }
            if (browserCount == 0)
            {
                AddNewBrowserTab("https://www.google.com");
            }
        }

        private void CloseCurrentBrowserTab()
        {
            if (tabControl.SelectedTab != null && !IsStaticNonBrowserTab(tabControl.SelectedTab))
            {
                CloseBrowserTab(tabControl.SelectedTab);
            }
        }

        private Button CreateNavButton(string text, string tip)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Color.FromArgb(45, 45, 45);
            btn.ForeColor = Color.White;
            btn.Dock = DockStyle.Fill;
            btn.Margin = new Padding(2);
            btn.Cursor = Cursors.Hand;
            toolTip.SetToolTip(btn, tip);
            return btn;
        }

        private bool ProtectHwnd(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            bool ok = SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);
            if (!ok)
            {
                ok = SetWindowDisplayAffinity(hwnd, WDA_MONITOR);
            }
            return ok;
        }

        private void ApplyProtection(bool enable)
        {
            if (!enable)
            {
                SetWindowDisplayAffinity(this.Handle, WDA_NONE);
                isProtected = false;
                btnToggleAffinity.BackColor = Color.FromArgb(160, 60, 60);
                UpdateToolbarResponsive(this.ClientSize.Width, true);
                return;
            }

            // 1. Tenta WDA_EXCLUDEFROMCAPTURE (Windows 10 2004+ / Windows 11 - trasparente)
            // 2. Fallback su WDA_MONITOR (Windows 7/8/10 LTSC/scuola/VM - schermo nero alla cattura)
            bool ok = ProtectHwnd(this.Handle);

            if (ok)
            {
                isProtected = true;
                btnToggleAffinity.BackColor = Color.FromArgb(34, 139, 34);
            }
            else
            {
                // 3. Se il monitor/driver del PC della scuola non supporta l'hardware affinity,
                // degrada silenziosamente SENZA bloccare l'interfaccia con popup di errore!
                isProtected = false;
                btnToggleAffinity.BackColor = Color.FromArgb(120, 80, 0);
            }
            UpdateToolbarResponsive(this.ClientSize.Width, true);
        }

        private void BtnToggleAffinity_Click(object sender, EventArgs e)
        {
            ApplyProtection(!isProtected);
        }

        // ==============================================================================
        // GESTIONE RIPRISTINO / VISIBILITÀ DA TRAY ICON
        // ==============================================================================
        public void RestoreWindow()
        {
            allowShowDisplay = true;
            this.Visible = true;
            this.WindowState = FormWindowState.Normal;
            ShowWindow(this.Handle, SW_RESTORE);
            ShowWindow(this.Handle, SW_SHOW);
            if (tbOpacity != null && tbOpacity.Value == 0)
            {
                SetOpacityExplicit(5);
            }
            else if (tbOpacity != null)
            {
                SetOpacityExplicit(tbOpacity.Value);
            }
            else
            {
                this.Opacity = 0.05;
            }
            UpdateToolbarResponsive(this.ClientSize.Width, true);
            SetForegroundWindow(this.Handle);
            this.BringToFront();
            this.Activate();
        }

        private void ToggleWindowFromTray()
        {
            if (!allowShowDisplay || !this.Visible || this.WindowState == FormWindowState.Minimized)
            {
                RestoreWindow();
            }
            else if (isClickThrough || Form.ActiveForm == this)
            {
                HideToTray();
            }
            else
            {
                RestoreWindow();
            }
        }

        private void HideToTray()
        {
            allowShowDisplay = false;
            this.Opacity = 0.0;
            ShowWindow(this.Handle, SW_HIDE);
            this.Visible = false;
            if (trayIcon != null) trayIcon.Visible = true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (this.WindowState == FormWindowState.Minimized)
            {
                HideToTray();
                return;
            }
            if (isMiniMode && tbMiniSize != null && this.WindowState == FormWindowState.Normal)
            {
                int clamped = Math.Max(tbMiniSize.Minimum, Math.Min(tbMiniSize.Maximum, this.Width));
                tbMiniSize.Value = clamped;
                lblMiniSize.Text = string.Format("Dim: {0}", clamped);
            }
            if (this.WindowState != FormWindowState.Minimized && !isMiniMode)
            {
                UpdateToolbarResponsive(this.ClientSize.Width, false);
            }
        }

        private void CycleTabs(bool reverse)
        {
            if (tabControl == null || tabControl.TabCount <= 2) return;
            int cycleCount = tabControl.TabCount - 1; // Esclude la scheda [+] finale
            if (cycleCount <= 1) return;
            int current = tabControl.SelectedIndex;
            if (current < 0 || current >= cycleCount) current = 0;
            int nextIdx = reverse
                ? (current - 1 + cycleCount) % cycleCount
                : (current + 1) % cycleCount;
            tabControl.SelectedIndex = nextIdx;
        }

        private TextBox GetFocusedTextBox()
        {
            Control c = this;
            while (c is ContainerControl)
            {
                Control inner = ((ContainerControl)c).ActiveControl;
                if (inner == null || inner == c) break;
                c = inner;
            }
            return c as TextBox;
        }

        private bool ShouldSkipDuplicateWebShortcut(string actionTag)
        {
            long nowTicks = Stopwatch.GetTimestamp();
            long windowTicks = (Stopwatch.Frequency * 180L) / 1000L;
            if (lastWebShortcutAction == actionTag && (nowTicks - lastWebShortcutTicks) < windowTicks)
            {
                return true;
            }
            lastWebShortcutAction = actionTag;
            lastWebShortcutTicks = nowTicks;
            return false;
        }

        private void DispatchWebViewShortcutMessage(string msg)
        {
            if (string.IsNullOrEmpty(msg) || ShouldSkipDuplicateWebShortcut(msg)) return;

            if (msg == "BOSS_KEY_ESC")
            {
                if (pnlFileBrowser != null && pnlFileBrowser.Visible) CloseProtectedFileBrowser();
                else HideToTray();
            }
            else if (msg == "PANIC_EXIT")
            {
                PanicExit();
            }
            else if (msg == "TOGGLE_CLICKTHROUGH")
            {
                ToggleClickThrough();
            }
            else if (msg == "TOGGLE_DARKMODE")
            {
                ToggleDarkMode();
            }
            else if (msg == "OPACITY_ZERO")
            {
                SetOpacityExplicit(0);
            }
            else if (msg == "OPACITY_FULL")
            {
                SetOpacityExplicit(100);
            }
            else if (msg == "TOGGLE_SHOW")
            {
                ToggleWindowFromTray();
            }
            else if (msg == "OPEN_PROTECTED_FILE")
            {
                OpenProtectedFileBrowser(FileBrowserMode.OpenMedia);
            }
        }

        // ==============================================================================
        // GESTIONE SCORCIATOIE DA TASTIERA GLOBALI (Senza conflitti con scorciatoie di Windows)
        // ==============================================================================
        private bool HandleShortcutKey(Keys key, bool ctrl, bool shift, bool alt, bool fromWebView)
        {
            // Boss Key: ESC (chiude prima menu o browser file interno, poi nasconde nella tray)
            if (key == Keys.Escape)
            {
                if (fromWebView && ShouldSkipDuplicateWebShortcut("BOSS_KEY_ESC")) return true;
                if (tabContextMenu != null && tabContextMenu.Visible)
                {
                    tabContextMenu.Close();
                    return true;
                }
                if (trayMenu != null && trayMenu.Visible)
                {
                    trayMenu.Close();
                    return true;
                }
                if (pnlFileBrowser != null && pnlFileBrowser.Visible)
                {
                    CloseProtectedFileBrowser();
                    return true;
                }
                if (Form.ActiveForm == this)
                {
                    HideToTray();
                    return true;
                }
                return false;
            }

            // Ctrl + A in qualsiasi TextBox WinForms (Note, Ricerca, URL, Browser File)
            if (!fromWebView && key == Keys.A && ctrl && !alt && !shift)
            {
                TextBox focusedTb = GetFocusedTextBox();
                if (focusedTb != null)
                {
                    focusedTb.SelectAll();
                    return true;
                }
            }

            // Panic Exit: Ctrl + Alt + Q oppure Ctrl + Shift + Q
            if (key == Keys.Q && ctrl && (alt || shift))
            {
                PanicExit();
                return true;
            }

            // Clic-Attraverso: Ctrl + Alt + X oppure Ctrl + Shift + X
            if (key == Keys.X && ctrl && (alt || shift))
            {
                if (!fromWebView || !ShouldSkipDuplicateWebShortcut("TOGGLE_CLICKTHROUGH"))
                {
                    ToggleClickThrough();
                }
                return true;
            }

            // Mostra / Nascondi rapido: Ctrl + Alt + P oppure Ctrl + Shift + P
            if (key == Keys.P && ctrl && (alt || shift))
            {
                if (!fromWebView || !ShouldSkipDuplicateWebShortcut("TOGGLE_SHOW"))
                {
                    ToggleWindowFromTray();
                }
                return true;
            }

            // Dark Mode Forzata: Ctrl + Shift + D (senza toccare Ctrl+D dei preferiti)
            if (key == Keys.D && ctrl && shift && !alt)
            {
                if (!fromWebView || !ShouldSkipDuplicateWebShortcut("TOGGLE_DARKMODE"))
                {
                    ToggleDarkMode();
                }
                return true;
            }

            // Opacità 0%: Ctrl + Alt + 0 oppure Ctrl + Shift + 0
            if ((key == Keys.D0 || key == Keys.NumPad0) && ctrl && (alt || shift))
            {
                if (!fromWebView || !ShouldSkipDuplicateWebShortcut("OPACITY_ZERO"))
                {
                    SetOpacityExplicit(0);
                }
                return true;
            }

            // Opacità 100%: Ctrl + Alt + 9 oppure Ctrl + Shift + 9
            if ((key == Keys.D9 || key == Keys.NumPad9) && ctrl && (alt || shift))
            {
                if (!fromWebView || !ShouldSkipDuplicateWebShortcut("OPACITY_FULL"))
                {
                    SetOpacityExplicit(100);
                }
                return true;
            }

            // F11: Fullscreen immersivo | F1: Mostra/Nascondi Barra
            if (!ctrl && !alt && !shift)
            {
                if (key == Keys.F11)
                {
                    ToggleFullScreen();
                    return true;
                }
                if (key == Keys.F1)
                {
                    ToggleMenuVisibility();
                    return true;
                }
            }

            // Scorciatoie solo Ctrl (!alt per evitare conflitti con AltGr su tastiera italiana, es. AltGr+])
            if (ctrl && !alt)
            {
                if (key == Keys.M)
                {
                    if (shift) ToggleMiniMode();
                    else ToggleMenuVisibility();
                    return true;
                }
                if (key == Keys.T && !shift)
                {
                    AddNewBrowserTab("https://www.google.com");
                    return true;
                }
                if (key == Keys.W && !shift)
                {
                    CloseCurrentBrowserTab();
                    return true;
                }
                if (key == Keys.O && !shift)
                {
                    if (!fromWebView || !ShouldSkipDuplicateWebShortcut("OPEN_PROTECTED_FILE"))
                    {
                        OpenProtectedFileBrowser(FileBrowserMode.OpenMedia);
                    }
                    return true;
                }
                if (!fromWebView && key == Keys.F && !shift)
                {
                    if (pnlFileBrowser != null && pnlFileBrowser.Visible && txtBrowserSearch != null)
                    {
                        txtBrowserSearch.Focus();
                        txtBrowserSearch.SelectAll();
                        return true;
                    }
                    if (tabControl != null && tabControl.SelectedTab == tabNotes && txtNoteSearch != null)
                    {
                        txtNoteSearch.Focus();
                        txtNoteSearch.SelectAll();
                        return true;
                    }
                    if (tabControl != null && tabControl.SelectedTab == tabAppunti && txtAppuntiSearch != null)
                    {
                        txtAppuntiSearch.Focus();
                        txtAppuntiSearch.SelectAll();
                        return true;
                    }
                }
                if (key == Keys.Tab)
                {
                    CycleTabs(shift);
                    return true;
                }
                if (key == Keys.Up || key == Keys.Add || key == Keys.Oemplus)
                {
                    SetOpacityExplicit(Math.Min(100, tbOpacity.Value + 5));
                    return true;
                }
                if (key == Keys.Down || key == Keys.Subtract || key == Keys.OemMinus)
                {
                    SetOpacityExplicit(Math.Max(0, tbOpacity.Value - 5));
                    return true;
                }
            }

            return false;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_KEYDOWN)
            {
                Keys key = (Keys)(int)m.WParam & Keys.KeyCode;
                bool ctrlPressed = (Control.ModifierKeys & Keys.Control) == Keys.Control;
                bool shiftPressed = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
                bool altPressed = (Control.ModifierKeys & Keys.Alt) == Keys.Alt;

                if (HandleShortcutKey(key, ctrlPressed, shiftPressed, altPressed, false))
                {
                    return true;
                }
            }
            return false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            bool ctrl = (keyData & Keys.Control) == Keys.Control;
            bool shift = (keyData & Keys.Shift) == Keys.Shift;
            bool alt = (keyData & Keys.Alt) == Keys.Alt;

            if (HandleShortcutKey(key, ctrl, shift, alt, false))
            {
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 1. Rendi immediatamente invisibile e azzera l'opacità PRIMA di qualsiasi altra operazione!
            // Questo impedisce al 100% che la finestra ricompaia o sfarfalli sullo schermo mentre i controlli vengono rilasciati.
            try
            {
                this.Opacity = 0.0;
                ShowWindow(this.Handle, SW_HIDE);
                this.Visible = false;
            }
            catch { }

            Application.RemoveMessageFilter(this);
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            try { if (fontOpacityNormal != null) fontOpacityNormal.Dispose(); } catch { }
            try { if (fontOpacitySmall != null) fontOpacitySmall.Dispose(); } catch { }

            // Svuota la clipboard per eliminare eventuali frammenti di testo o credenziali copiate
            try { Clipboard.Clear(); } catch { }

            DisposeAllWebViews(false);

            // Cancellazione e distruzione totale della cartella della sessione
            CleanupSessionFolder();

            base.OnFormClosing(e);
        }

        private void DisposeAllWebViews(bool forceKillOwnBrowser)
        {
            uint ownWebViewPid = 0;
            try
            {
                if (tabControl != null)
                {
                    foreach (TabPage tab in tabControl.TabPages)
                    {
                        foreach (Control c in tab.Controls)
                        {
                            if (c is WebView2)
                            {
                                WebView2 wv = (WebView2)c;
                                try
                                {
                                    if (ownWebViewPid == 0 && wv.CoreWebView2 != null)
                                    {
                                        ownWebViewPid = wv.CoreWebView2.BrowserProcessId;
                                    }
                                }
                                catch { }
                                try { wv.Dispose(); } catch { }
                            }
                        }
                    }
                }
            }
            catch { }

            if (forceKillOwnBrowser && ownWebViewPid > 0)
            {
                try
                {
                    using (Process proc = Process.GetProcessById((int)ownWebViewPid))
                    {
                        if (!proc.HasExited)
                        {
                            proc.Kill();
                            proc.WaitForExit(1000);
                        }
                    }
                }
                catch { }
            }
        }

        private static void CleanupSessionFolder()
        {
            string targetFolder = activeSessionFolder;
            if (string.IsNullOrEmpty(targetFolder)) return;
            activeSessionFolder = null;

            // 1. Tenta la cancellazione immediata in-process
            try
            {
                if (Directory.Exists(targetFolder))
                {
                    Directory.Delete(targetFolder, true);
                }
            }
            catch
            {
                // 2. Se WebView2/Crashpad sta ancora rilasciando i file aperti, avvia un worker nascosto con retry
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = "cmd.exe";
                    psi.Arguments = string.Format("/c for /L %i in (1,1,10) do @(if exist \"{0}\" (rd /s /q \"{0}\" >nul 2>&1 & if exist \"{0}\" ping 127.0.0.1 -n 2 >nul))", targetFolder);
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
                catch { }
            }

            // 3. Rimuovi anche l'eventuale vecchia cartella residua in LocalAppData
            try
            {
                string oldAppData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PrivateViewer"
                );
                if (Directory.Exists(oldAppData))
                {
                    Directory.Delete(oldAppData, true);
                }
            }
            catch { }
        }

        private static void CleanOrphanedTempSessions()
        {
            try
            {
                string tempDir = Path.GetTempPath();
                foreach (string dir in Directory.GetDirectories(tempDir, "PV_TempSession_*"))
                {
                    try { Directory.Delete(dir, true); } catch { }
                }

                string oldAppData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PrivateViewer"
                );
                if (Directory.Exists(oldAppData))
                {
                    Directory.Delete(oldAppData, true);
                }
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            // Trascinamento diretto della barra del titolo senza contorno di sistema / Aero Snap visibile
            if (m.Msg == 0x00A1 && m.WParam.ToInt32() == 2) // WM_NCLBUTTONDOWN + HTCAPTION
            {
                isCustomMoving = true;
                dragAnchorScreen = Control.MousePosition;
                dragStartFormLoc = this.Location;
                SetCapture(this.Handle);
                return;
            }
            if (isCustomMoving && m.Msg == 0x0200) // WM_MOUSEMOVE
            {
                Point cur = Control.MousePosition;
                this.Location = new Point(
                    dragStartFormLoc.X + (cur.X - dragAnchorScreen.X),
                    dragStartFormLoc.Y + (cur.Y - dragAnchorScreen.Y)
                );
                return;
            }
            if (isCustomMoving && (m.Msg == 0x0202 || m.Msg == 0x0215)) // WM_LBUTTONUP / WM_CAPTURECHANGED
            {
                isCustomMoving = false;
                ReleaseCapture();
                return;
            }
            if (WM_SHOW_FIRST_INSTANCE != 0 && (uint)m.Msg == WM_SHOW_FIRST_INSTANCE)
            {
                RestoreWindow();
                return;
            }
            if (m.Msg == WM_HOTKEY)
            {
                int hotkeyId = m.WParam.ToInt32();
                if (hotkeyId == HOTKEY_CLICKTHROUGH)
                {
                    ToggleClickThrough();
                    return;
                }
                if (hotkeyId == HOTKEY_PANIC)
                {
                    PanicExit();
                    return;
                }
                if (hotkeyId == HOTKEY_OPACITY_ZERO)
                {
                    SetOpacityExplicit(0);
                    return;
                }
                if (hotkeyId == HOTKEY_OPACITY_FULL)
                {
                    RestoreWindow();
                    SetOpacityExplicit(100);
                    return;
                }
                if (hotkeyId == HOTKEY_TOGGLE_SHOW)
                {
                    ToggleWindowFromTray();
                    return;
                }
            }
            if (m.Msg == WM_SYSCOMMAND)
            {
                int cmd = (int)m.WParam & 0xFFF0;
                if (cmd == SC_MINIMIZE)
                {
                    // Evita l'animazione di Windows che fa ricomparire o lampeggiare la finestra
                    HideToTray();
                    return;
                }
                if (cmd == SC_CLOSE)
                {
                    this.Opacity = 0.0;
                    ShowWindow(this.Handle, SW_HIDE);
                    this.Visible = false;
                }
            }
            base.WndProc(ref m);
        }
    }
}
