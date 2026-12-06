# PROGRESS — Warung Simulator

Terakhir diperbarui: 2026-12-06

## Fokus Saat Ini: MainMenu Completion (Sesuai Flowchart Gameplay)
Alur lengkap MainMenu yang telah diimplementasikan pada script:
- `Buka Warung` -> `Panel_BukaWarung` (Input Nama Warung + validasi + proteksi save lama) -> `Panel_Loading` (`LoadSceneAsync`) -> `MainScene`
- `Lanjutkan` -> `Panel_Lanjutkan` (cek `WarungSaveData.HasSaveData()`, tampilkan info warung & kas atau feedback belum ada save) -> `Panel_Loading` -> `MainScene`
- `Pengaturan` -> `Pengaturan` (`Slider_Music` & `Slider_SFX` terhubung ke `AudioManager` + `PlayerPrefs`, `Panel_MainMenu` tetap terlihat di belakang)
- `Keluar` -> `Panel_ExitConfirm` (Ya / Tidak)
- Audio menu: `AudioManager` di `MainMenu.unity` + `MenuButtonSFX` otomatis pada semua tombol (`PlayButtonHover`, `PlayButtonClick`).

## File Utama yang Ditambahkan/Diperbarui
- `Assets/_WarungSimulator/Scripts/audio/audiomanager.cs` (load/save volume dari `PlayerPrefs`, `PreloadSFX()`)
- `Assets/_WarungSimulator/Scripts/Core/WarungSaveData.cs`
- `Assets/_WarungSimulator/Scripts/UI/MenuButtonSFX.cs`
- `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs`
- `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs`
