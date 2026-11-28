# StikKu

Penerjemah stik untuk Windows. StikKu membaca stik fisikmu dalam mode apa pun (D, X, atau Switch Pro), lalu
menerjemahkannya menjadi bentuk yang dimengerti aplikasi yang sedang aktif:

| Aplikasi yang aktif | Stik menjadi |
|---|---|
| Game yang mendukung stik Xbox | **Stik X** — Xbox 360 virtual (XInput) |
| Game lama yang hanya mengenal DirectInput | **Stik D** — DualShock 4 virtual |
| Game/aplikasi tanpa dukungan stik | **Keyboard + Mouse** |
| Aplikasi lain | **Mati** — StikKu tidak mengirim apa pun |

Profil berpindah otomatis mengikuti jendela yang sedang aktif. Contoh bawaan: profil **Palworld** menjadikan stik
apa pun sebagai stik Xbox saat `Palworld-WinGDK-Shipping.exe` aktif.

## Fitur

- **Profil per aplikasi** yang berpindah otomatis, plus profil cadangan untuk aplikasi tanpa profil (bawaan: Mati).
- **Pemetaan** setiap tombol, trigger, dan analog ke: tombol stik virtual, tombol/kombinasi keyboard (mis. `Alt+Tab`),
  tombol mouse, gerak mouse, scroll, atau tombol arah (mis. WASD).
- **Pengaturan analog**: deadzone dalam/luar, kurva respons, dan pembalik sumbu.
- **Lewati otomatis**: kalau stikmu sudah bermode sama dengan keluaran profil, StikKu tidak membuat stik virtual
  sehingga game tidak menerima input dobel.
- **Tes langsung**: gambar stik yang menyala saat tombol ditekan, beserta keluaran yang dihasilkan.
- **Getaran** dari game diteruskan ke stik fisik.
- **Kenali Stik**: wizard untuk stik generik yang belum dikenal.
- Berjalan di **tray**; opsi **jalankan saat Windows mulai**.

## Prasyarat

- Windows 10/11 64-bit dan [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download).
- **[ViGEmBus v1.22.0](https://github.com/nefarius/ViGEmBus/releases)** untuk Stik X/D. Mode Keyboard + Mouse
  tidak membutuhkannya. StikKu tidak pernah memasang driver sendiri.
- Opsional: **[HidHide](https://github.com/nefarius/HidHide/releases)**, untuk menyembunyikan stik asli dari game
  bila terjadi input dobel (lihat tombol *Panduan HidHide* di StikKu).

## Cara pakai

1. Jalankan `StikKu.exe`. Ikon **S** muncul di tray; menutup jendela hanya menyembunyikannya.
2. Colokkan stik. Status atas menampilkan nama stik dan modenya (D/X).
3. Pilih profil di kiri, atur **Stik menjadi**, tambahkan aplikasinya (*Tambah dari aplikasi berjalan…*), lalu
   ubah pemetaan dengan tombol **Ubah**. Semua perubahan langsung tersimpan dan berlaku.
4. Buka game-nya. Profil berpindah otomatis; status menampilkan profil dan mode yang aktif.

Catatan:

- Pemetaan mengikuti **posisi** tombol, bukan huruf: tombol bawah = A Xbox, termasuk di Switch Pro.
- Keyboard/mouse tiruan tidak sampai ke aplikasi yang berjalan sebagai Administrator, kecuali StikKu juga
  dijalankan sebagai Administrator.
- Game online dengan anti-cheat ketat mungkin menolak input tiruan.
- Mode D/X di stik fisik diatur firmware stiknya (mis. menahan tombol Home), bukan oleh StikKu.

Data disimpan di `%APPDATA%\StikKu\`: `profiles\*.json`, `settings.json`, `mappings.txt` (hasil Kenali Stik), dan
`logs\`.

## Build dan tes

```powershell
dotnet test
dotnet publish src/StikKu.App -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Pemeriksaan yang hanya bisa dijalankan di Windows sungguhan (SDL, ViGEm, SendInput), tanpa stik fisik:

```powershell
$p = Start-Process .\publish\StikKu.exe -ArgumentList '--selftest' -Wait -PassThru; $p.ExitCode
Get-Content "$env:APPDATA\StikKu\logs\selftest.txt"
```

Jalankan self-test saat StikKu lain sedang tidak berjalan. Daftar uji manual dengan stik ada di
[docs/uji-manual.md](docs/uji-manual.md).

## Arsitektur

```
Stik fisik ──SDL3──▶ GamepadState ──Mapper(profil aktif)──▶ OutputFrame
                                                       ├─▶ ViGEm (Stik X / Stik D)
                                                       └─▶ SendInput (keyboard / mouse)
Jendela aktif ──SetWinEventHook──▶ nama .exe ──▶ pilih profil ──▶ MapperSession
```

- `src/StikKu.Core` — logika murni yang dites: profil + JSON, `Mapper`, `MapperSession`, aturan lewati otomatis.
- `src/StikKu.App` — WPF (UI, tray) dan adaptor Windows: SDL3, ViGEm, `SendInput`, pemantau jendela aktif.
  Satu thread input ~1 kHz menerima perintah lewat antrean.
- `tests/StikKu.Core.Tests` — tes xUnit.

## Pustaka pihak ketiga

| Pustaka | Lisensi |
|---|---|
| [SDL3](https://www.libsdl.org/) lewat ppy.SDL3-CS | zlib (SDL), MIT (binding) |
| [Nefarius.ViGEm.Client](https://github.com/nefarius/ViGEm.NET) | MIT |
| [H.NotifyIcon](https://github.com/HavenDV/H.NotifyIcon) | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MIT |
