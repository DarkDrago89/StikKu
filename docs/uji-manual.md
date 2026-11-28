# Uji manual StikKu

Jalankan dulu `StikKu.exe --selftest` (lihat README) saat tidak ada StikKu lain yang berjalan; semua baris harus `OK`.

## M1 — Stik X (Palworld)

- [ ] ViGEmBus terpasang; status atas menampilkan "ViGEmBus: ✓ terpasang".
- [ ] Stik mode D tersambung; status menampilkan "… · mode D", Tes langsung menyala saat tombol ditekan.
- [ ] Palworld aktif → status "Palworld · Stik X virtual aktif"; jalan, lompat (tombol bawah), menu, kamera bekerja.
- [ ] Alt-tab ke desktop lalu kembali → game tidak melapor stik dicabut.
- [ ] Stik dipindah ke mode X → status "Lewati otomatis", tidak ada input dobel.
- [ ] Tray → Keluar menutup StikKu.

## M2 — Pengganti keyboard

- [ ] File Explorer (profil Desktop): analog kiri = kursor, analog kanan = scroll, tombol bawah = klik kiri,
      tombol kanan = klik kanan, D-pad = panah.
- [ ] Profil baru "Notepad" (Keyboard + Mouse) untuk `notepad.exe`: tombol bawah = spasi, analog kiri = w/a/s/d.
- [ ] Satu tombol diubah ke `Alt+Tab` (isian manual) → menekannya berpindah jendela.
- [ ] Ganti nama dan duplikat profil berhasil; profil "Mati" tidak bisa dihapus/diganti nama.
- [ ] Slider deadzone digeser → tersimpan setelah dilepas (buka ulang StikKu, nilainya tetap).

## M3 — Fitur lengkap

- [ ] Profil Stik D aktif → `joy.cpl` menampilkan "Wireless Controller" dan tombolnya bereaksi.
- [ ] Getaran di Palworld terasa di stik (bila stiknya punya motor getar).
- [ ] *Panduan HidHide* terbuka; status HidHide sesuai kenyataan.
- [ ] Centang *Jalankan saat Windows mulai* → setelah restart, StikKu ada di tray tanpa jendela; hapus centang
      → tidak lagi berjalan otomatis.
- [ ] Banner peringatan muncul saat ViGEmBus tidak ada (profil Stik X aktif) atau saat ada risiko input dobel.
- [ ] Stik yang "belum dikenali" (bila ada): *Kenali stik* → ikuti langkahnya → stik terbaca normal.
