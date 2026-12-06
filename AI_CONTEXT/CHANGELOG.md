# CHANGELOG

## 2026-12-06 — MainMenu: Fix Pengaturan + Lanjutkan, Keluar, Audio Menu
- **Modified** `Assets/_WarungSimulator/Scripts/audio/audiomanager.cs` — sinkronisasi `MusicVolume` & `SFXVolume` lewat `PlayerPrefs` dan pemanggilan `PreloadSFX()`.
- **Added** `Assets/_WarungSimulator/Scripts/UI/MenuButtonSFX.cs` — trigger `PlayButtonHover()` & `PlayButtonClick()` otomatis untuk Button UI.
- **Modified** `Assets/_WarungSimulator/Scripts/Core/WarungSaveData.cs` — tambah `GetSavedMoney()`.
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs` — `Panel_MainMenu` tetap tampil di belakang popup (tiang bendera tidak hilang), 2 slider volume terpisah (`Slider_Music`, `Slider_SFX`), `Panel_Lanjutkan`, `Panel_ExitConfirm`, dan `MenuButtonSFX` otomatis.
- **Modified** `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs` — tambah menu `Setup Sisa MainMenu (Pengaturan, Lanjutkan, Keluar, Audio)` untuk memperbaiki slider Pengaturan, membuat `Panel_Lanjutkan`, `Panel_ExitConfirm`, `AudioManager` MainMenu, dan mematikan `FreeCamera`.
