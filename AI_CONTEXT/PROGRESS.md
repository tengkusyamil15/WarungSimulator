# PROGRESS — Warung Simulator

Terakhir diperbarui: 2026-12-06

## Fokus Saat Ini: MainMenu & BootScene Completion (Game Jam)
Alur lengkap dari game dibuka hingga gameplay:
`BootScene (JAGA WARUNG + ProgressBar Async) -> MainMenu -> Buka Warung / Lanjutkan / Pengaturan / Keluar -> MainScene`

## Yang Sudah Dikerjakan
- **BootScene (`BootSceneLoader.cs` + `WarungMainMenuPopupEditor.SetupBootScene`)**:
  - Loading awal asynchronous menuju `MainMenu` dengan `ProgressBar`, `TXT_LoadingStatus`, `TXT_GameTips`, background warung, dan judul `"JAGA WARUNG"` (font `Matcha Squishy SDF`, gradient kuning-oranye + outline coklat).
  - Otomatis mendaftarkan urutan Build Settings: `BootScene` (0) -> `MainMenu` (1) -> `MainScene` (2).
- **MainMenu (`MainMenuUI.cs` + `MenuButtonSFX.cs` + `AudioManager` + `WarungSaveData.cs`)**:
  - `Panel_MainMenu` tetap terlihat di belakang popup, dikunci via `CanvasGroup` saat popup aktif.
  - Navigasi keyboard `Up`/`Down`/`Left`/`Right` + `Enter` + `Esc` pada semua panel dan tombol.
  - Popup Buka Warung (input nama warung + validasi + konfirmasi timpa save + loading async ke `MainScene`), Popup Lanjutkan (info save / feedback belum ada save), Popup Pengaturan (`Slider_Music` & `Slider_SFX` -> `AudioManager` + `PlayerPrefs`), dan Popup Keluar (teks hover `Ya` / `Tidak` tanpa kotak).
