# CHANGELOG

## 2026-12-06 — MainMenu: Animasi Angin Sepoi-Sepoi Kartun 2D (`WindStreaksUI`)
- **Added/Refined** `Assets/_WarungSimulator/Scripts/UI/WindStreaksUI.cs` — animasi hembusan angin kartun *draw-on / draw-off* menyusuri kurva S dan pusaran spiral mulus, plus daun melayang pelan.
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs` — otomatis memasang `FX_WindBreeze` di antara `IMG_Background` dan `Panel_MainMenu`.

## 2026-12-06 — MainMenu: Efek Angin Spanduk/Bendera & Navigasi 4 Arah Bendera Keluar
- **Added** `Assets/_WarungSimulator/Scripts/UI/WindFlutterUI.cs` — efek kain tertiup angin real-time (`BaseMeshEffect` subdivisi grid + gelombang sinus lembut) dengan mode `BothEndsPinned` (spanduk) dan `RightEdgePinned` (bendera keluar).
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MenuButtonSFX.cs` — sinkronisasi `EventSystem` saat hover pointer dan dukungan `EnableImageScaleHover` untuk tombol sprite `ColorTint`.
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs` — navigasi 4 arah (`Up`/`Down`/`Left`/`Right`) ke Bendera Keluar (`BTN_Keluar`), highlight visual jelas pada Bendera Keluar saat selected/hover, dan pemasangan `WindFlutterUI` otomatis pada 3 spanduk & Bendera Keluar.

## 2026-12-06 — BootScene (Loading Awal JAGA WARUNG -> MainMenu)
- **Added** `Assets/_WarungSimulator/Scripts/UI/BootSceneLoader.cs` — loading asynchronous `BootScene -> MainMenu` dengan progress bar, status teks, dan tips gameplay acak.
- **Modified** `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs` — tambah menu `Warung Simulator/MainMenu/Setup BootScene (Loading Awal)` yang memakai background warung + judul `"JAGA WARUNG"` (`Matcha Squishy SDF`) + mendaftarkan `BootScene.unity` ke indeks 0 Build Settings.

## 2026-12-06 — MainMenu: Text Hover Keluar & Navigasi Keyboard Up/Down
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MenuButtonSFX.cs` — tambah efek hover tulisan (skala + warna teks) untuk tombol transparan serta dukungan `OnSelect`, `OnDeselect`, `OnSubmit` untuk keyboard.
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs` — tambah navigasi keyboard `Up`/`Down` eksplisit pada `Panel_MainMenu` & `Pengaturan`, auto-select tombol pertama tiap panel, lock `CanvasGroup` pada `Panel_MainMenu` saat popup aktif, dan mode tombol teks transparan pada `BTN_ExitYa` & `BTN_ExitTidak`.
- **Modified** `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs` — pertahankan font TMP custom user di `Panel_ExitConfirm` dan gunakan tombol teks transparan untuk `Ya` & `Tidak`.

## 2026-12-06 — MainMenu: Fix Pengaturan + Lanjutkan, Keluar, Audio Menu
- **Modified** `Assets/_WarungSimulator/Scripts/audio/audiomanager.cs` — sinkronisasi `MusicVolume` & `SFXVolume` lewat `PlayerPrefs` dan pemanggilan `PreloadSFX()`.
- **Added** `Assets/_WarungSimulator/Scripts/UI/MenuButtonSFX.cs` — trigger `PlayButtonHover()` & `PlayButtonClick()` otomatis untuk Button UI.
- **Modified** `Assets/_WarungSimulator/Scripts/Core/WarungSaveData.cs` — tambah `GetSavedMoney()`.
- **Modified** `Assets/_WarungSimulator/Scripts/UI/MainMenuUI.cs` — `Panel_MainMenu` tetap tampil di belakang popup (tiang bendera tidak hilang), 2 slider volume terpisah (`Slider_Music`, `Slider_SFX`), `Panel_Lanjutkan`, `Panel_ExitConfirm`, dan `MenuButtonSFX` otomatis.
- **Modified** `Assets/_WarungSimulator/Scripts/Editor/WarungMainMenuPopupEditor.cs` — tambah menu `Setup Sisa MainMenu (Pengaturan, Lanjutkan, Keluar, Audio)` untuk memperbaiki slider Pengaturan, membuat `Panel_Lanjutkan`, `Panel_ExitConfirm`, `AudioManager` MainMenu, dan mematikan `FreeCamera`.
