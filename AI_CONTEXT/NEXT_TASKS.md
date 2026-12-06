# NEXT TASKS — MainMenu Completion

> **Batasan Tim:** Folder `Assets/_WarungSimulator/Art/Sprites/UI Gameplay/` dan `MainScene.unity` ditangani oleh anggota tim lain — jangan diubah selama pengerjaan MainMenu.

1. **Jalankan di Unity Editor (`MainMenu.unity`)**:
   - Jalankan `Warung Simulator > MainMenu > Setup Sisa MainMenu (Pengaturan, Lanjutkan, Keluar, Audio)`.
   - Jika `Panel_BukaWarung` / `Panel_Loading` perlu disegarkan, jalankan juga `Setup Popup Buka Warung & Loading`.
   - Uji seluruh alur di Play Mode (`Buka Warung`, `Lanjutkan`, `Pengaturan` slider Music & SFX, `Keluar`, BGM & SFX tombol), lalu simpan `MainMenu.unity`.
2. **Integrasi `BootScene.unity`**:
   - Tambahkan script transisi otomatis `BootScene -> MainMenu` dan daftarkan `BootScene.unity` di urutan 0 Build Profiles jika diperlukan.
3. **Integrasi Save Gameplay (Tahap MainScene nanti setelah diizinkan tim)**:
   - Hubungkan `WarungSaveData` dengan `MoneyManager`, `ProductUnlockManager`, dan `CustomerManager` serta tampilkan `WarungSaveData.GetWarungName()` di `UI Nama Warung`.

