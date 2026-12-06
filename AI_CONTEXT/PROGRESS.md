# PROGRESS — Warung Simulator

Terakhir diperbarui: 2026-12-06

## Fokus Saat Ini: MainMenu Completion (Sesuai Flowchart Gameplay)
Alur yang diterapkan:
`BootScene -> MainMenu -> Buka Warung -> Input Nama Warung -> Loading Screen -> MainScene`

## Yang Sudah Dikerjakan
1. **Pemulihan Aset UI Lama & Pop up**:
   - Seluruh `.meta` sprite lama (`Background`, `Bendera`, `Spanduk`) dan aset popup (`Pop up - Pengaturan`, `Pop up Keluar`, `UI Gameplay`) dipulihkan ke mode `Multiple` + data *slice* aslinya.
2. **Alur Buka Warung & Loading Screen Async**:
   - `WarungSaveData.cs`: menyimpan nama warung (`PlayerPrefs`) dan mengecek data save lama (`HasSaveData()`).
   - `MainMenuUI.cs`: mendukung `Panel_BukaWarung` (`TMP_InputField` nama warung, validasi tidak kosong, tombol Konfirmasi & Kembali, proteksi `Panel_OverwriteConfirm` jika ada save lama) dan `Panel_Loading` (`SceneManager.LoadSceneAsync`).
   - `WarungMainMenuPopupEditor.cs`: menu `Warung Simulator/MainMenu/Setup Popup Buka Warung & Loading` yang membangun `Panel_BukaWarung` (menggunakan sub-sprite `Pop Up Menu_Buka Warung_Tanpa Nama_0` hasil *slice* user) dan `Panel_Loading` tanpa mengubah `.meta` maupun UI lama.
