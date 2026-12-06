# PROGRESS — Warung Simulator

Terakhir diperbarui: 2026-12-06

## Fokus Saat Ini: MainMenu & BootScene Completion (Game Jam)
Alur lengkap dari game dibuka hingga gameplay:
`BootScene (JAGA WARUNG + ProgressBar Async) -> MainMenu -> Buka Warung / Lanjutkan / Pengaturan / Keluar -> MainScene`

## Yang Sudah Dikerjakan
- **BootScene (`BootSceneLoader.cs` + `WarungMainMenuPopupEditor.SetupBootScene`)**:
  - Loading awal asynchronous menuju `MainMenu` dengan `ProgressBar`, `TXT_LoadingStatus`, `TXT_GameTips`, background warung, dan judul `"JAGA WARUNG"` (`Matcha Squishy SDF`).
  - Urutan Build Settings: `BootScene` (0) -> `MainMenu` (1) -> `MainScene` (2).
- **MainMenu (`MainMenuUI.cs` + `MenuButtonSFX.cs` + `WindFlutterUI.cs` + `AudioManager` + `WarungSaveData.cs`)**:
  - **Efek Tertiup Angin (`WindFlutterUI.cs` & `WindStreaksUI.cs`)**: 3 spanduk (`Buka Warung`, `Lanjutkan`, `Pengaturan`) berkibar lembut di bagian tengah kain dengan kedua ujung tali tetap menempel di tiang (`BothEndsPinned`), Bendera Keluar berkibar di sisi kiri dengan sisi kanan menempel di kayu (`RightEdgePinned`), dan garis angin sepoi-sepoi + daun melayang bergaya Roblox (`FX_WindBreeze`) melintas di belakang menu.
  - **Navigasi Keyboard 4 Arah (`Up`/`Down`/`Left`/`Right` + `Enter` + `Esc`)**: terhubung ke semua tombol termasuk Bendera Keluar (`BTN_Keluar`), dilengkapi highlight warna + scale pop (`1.10x`) saat terpilih.
  - **Popup & Audio**: `Panel_BukaWarung` (input nama warung + validasi + konfirmasi timpa save + loading async ke `MainScene`), `Panel_Lanjutkan`, `Pengaturan` (`Slider_Music` & `Slider_SFX` -> `AudioManager` + `PlayerPrefs`), `Panel_ExitConfirm` (teks hover `Ya`/`Tidak` tanpa kotak), dan `Panel_MainMenu` tetap terlihat di belakang popup.
