# KNOWN ISSUES

## MainMenu
- `UI Guide.png` belum ditemukan di dalam folder `Assets/`.
- `MainMenu.unity` belum memiliki `AudioManager` (BGM dan SFX hover/click menu belum aktif).
- `BootScene.unity` memiliki UI `Canvas_Boot`, tetapi tidak memiliki script dan belum masuk `EditorBuildSettings.asset`.
- `IMG_StartDecoration` dan `IMG_Tutorial` di `MainMenu.unity` masih memiliki `m_Sprite: null`.
- `MenuSpanduk` (`GO:1160865055`) tidak memiliki komponen `VerticalLayoutGroup`; posisi tombol diatur manual.

## MainScene (Belum Diubah — Menunggu Giliran)
- `CustomerManager.messageText` dan `PlayerInteraction.interactionPrompt` menunjuk ke objek TMP_Text yang sama (`{fileID: 1539571436}`), sehingga pesan customer bisa langsung tertutup oleh `PlayerInteraction.HidePrompt()`.
- Terdapat 2 komponen `KulkasDoor` di `MainScene.unity` yang menunjuk ke `tutupKulkas` yang sama.
- `prefab_beras.asset` dan `prefab_telur.asset` belum memiliki `itemIcon`.
