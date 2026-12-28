# CleanYourTV Desktop (Windows WPF)

Aplikasi gabungan **TV Launcher bergaya Apple TV / CleanYourTV** untuk komputer Windows **+** **ADB Manager** untuk mengelola perangkat Android TV / Google TV asli melalui Wi-Fi.

Referensi resmi: [gathin23/cleanyourtv](https://github.com/gathin23/cleanyourtv)

## Cara Menjalankan
Jalankan langsung file:
`CleanYourTV.exe`

Untuk mengompilasi ulang dari kode sumber (tanpa perlu install SDK tambahan, cukup bawaan Windows .NET Framework 4.8):
```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

## Fitur Utama

### 1. TV Launcher di Komputer
- **Tampilan Sinematik Ala Apple TV:** Dock aplikasi utama di bar kaca buram, Top Shelf hero display dengan **Ambient Glow** yang berubah warna mengikuti aplikasi yang sedang dipilih.
- **6 Tema CleanYourTV Instan:** `Pure Black`, `Aurora`, `Midnight Glass`, `Onyx`, `Twilight`, dan `Six Columns`.
- **Mode Aplikasi Layar Penuh:** Link streaming (Netflix, YouTube TV, Prime Video, Disney+ Hotstar, Vidio, Spotify, Bstation, Apple TV+, iQIYI, Twitch, Plex) otomatis terbuka via Edge App Mode (tanpa tab/toolbar browser).
- **Perpustakaan Aplikasi:** Tambah pintasan website, file `.exe`, atau folder lokal, serta pulihkan aplikasi tersembunyi.
- **Clock Screensaver:** Jam tipis yang bergeser halus (anti burn-in) aktif otomatis saat idle atau tekan tombol `S`.
- **Statistik Sistem:** Sapaan waktu, jam, tanggal bahasa Indonesia, status jaringan/IP lokal, serta baris statistik CPU/RAM/Disk.

### 2. CleanYourTV ADB Manager (Android TV Asli)
- **Koneksi Wi-Fi / ADB + Deteksi Otomatis:** Mendeteksi `adb.exe` dan `scrcpy.exe` di komputer Anda.
- **Pratinjau Layar & Mirror:** Ambil screenshot langsung dari TV dan jalankan kontrol real-time via `scrcpy`.
- **Remote Control Virtual:** Tombol D-Pad, OK, Back, Home, Menu, Settings, Power, Mute, Play/Pause, Volume +/-.
- **Debloat Aman & Reversibel:**
  - Menggunakan `pm disable-user --user 0` (tidak pernah uninstall).
  - **Proteksi Inti CleanYourTV:** Paket penting sistem Android TV dikunci otomatis (`DILINDUNGI`) agar tidak menyebabkan bootloop.
  - **Auto-Backup:** Setiap aksi debloat otomatis menulis cadangan JSON & file daftar restore di `%AppData%\CleanYourTVDesktop\backups\`.
  - **Preset Bawaan & Katalog 560+ Model Online:** Ambil daftar `debloat.txt` terbaru langsung dari GitHub `gathin23/cleanyourtv`!
- **Editor & Push Tema `config.json`:** Terapkan tema ke Launcher PC, ekspor JSON, atau push ke Android TV via ADB.

## Pintasan Keyboard (Launcher)
- `Panah (← ↑ ↓ →)` : Navigasi ubin aplikasi
- `Enter / Spasi` : Buka aplikasi yang dipilih
- `M` atau Klik Kanan : Menu ubin (Pasang/lepas Dock, geser urutan, sembunyikan, hapus)
- `A` : Buka ADB Manager
- `S` : Jalankan Clock Screensaver
- `T` : Pengaturan & Ganti Tema
- `L` : Perpustakaan Aplikasi
- `F11` : Toggle Mode Layar Penuh
- `Esc` : Tutup popup / kembali ke Launcher
