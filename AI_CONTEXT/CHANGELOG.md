# CHANGELOG

## 2026-12-06 — MainMenu: Popup Buka Warung & Loading Screen (Sub-sprite Multiple Safe)
- **Restored** `.meta` sprite `MainMenu/{Background,Bendera,Spanduk}`, `Pop up - Pengaturan`, `Pop up Keluar`, dan `UI Gameplay` ke mode `Multiple` + data *slice* asli.
- **Added** `Assets/_WarungSimulator/Scripts/Core/WarungSaveData.cs`.
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs` — alur `Buka Warung -> Input Nama Warung -> Loading Screen -> MainScene` + validasi + konfirmasi timpa save.
- **Added** `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs` — `Warung Simulator/MainMenu/Setup Popup Buka Warung & Loading` (memakai sub-sprite `Pop Up Menu_Buka Warung_Tanpa Nama_0`, aman terhadap `.meta` dan UI lama).
