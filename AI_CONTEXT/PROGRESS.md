# PROGRESS — Warung Simulator

Terakhir diperbarui: 2026-12-06

## Fokus Saat Ini: MainMenu Completion
Seluruh sistem MainMenu telah terhubung sesuai flowchart dan desain user:
- `Panel_MainMenu` tetap terlihat di belakang popup, namun interaksi & fokusnya dikunci (`CanvasGroup`) selama popup aktif.
- Navigasi keyboard (`Arrow Up/Down/Left/Right` + `Enter`/`Space` + `Esc`) aktif pada `Panel_MainMenu` (`BTN_BukaWarung` <-> `BTN_Lanjutkan` <-> `BTN_Pengaturan` <-> `BTN_Keluar`) serta semua popup (`Panel_BukaWarung`, `Panel_Lanjutkan`, `Pengaturan`, `Panel_ExitConfirm`).
- `BTN_ExitYa` & `BTN_ExitTidak` tampil tanpa background kotak (hanya tulisan), dengan efek hover membesar + berubah warna via `MenuButtonSFX` baik melalui mouse maupun keyboard.
- Audio BGM, Hover SFX, Click SFX, dan slider `Music` / `SFX` terintegrasi dengan `AudioManager` + `PlayerPrefs`.

## File yang Terlibat
- `Assets/_WarungSimulator/Scripts/UI/MenuButtonSFX.cs`
- `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs`
- `Assets/_WarungSimulator/Scripts/audio/audiomanager.cs`
- `Assets/_WarungSimulator/Scripts/Core/WarungSaveData.cs`
- `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs`
