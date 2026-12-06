# NEXT TASKS — MainMenu Completion

1. **Jalankan di Unity Editor**:
   - Buka `MainMenu.unity`, jalankan `Warung Simulator > MainMenu > Setup Popup Buka Warung & Loading`, uji alur Buka Warung ("Warung Budi") -> Loading Screen -> `MainScene` di Play Mode, lalu simpan `MainMenu.unity`.
2. **Popup Lanjutkan**:
   - Gunakan aset `Pop up - Lanjutkan`, integrasikan dengan `WarungSaveData.HasSaveData()` (tampilkan feedback jika belum ada save, dan muat ke Loading Screen -> `MainScene` jika ada save).
3. **Popup Pengaturan**:
   - Gunakan sub-sprite `Pop up - Pengaturan` mengikuti referensi `Pop Up Menu_Pengaturan_Contoh Implementasi.png` (slider volume terhubung ke `AudioManager`, sensitivitas mouse, simpan ke `PlayerPrefs`).
4. **Popup Keluar**:
   - Gunakan sub-sprite `Pop up Keluar`, buat konfirmasi Ya (`Application.Quit()`) dan Tidak.
5. **BootScene & Audio Menu**:
   - Hubungkan `BootScene` -> `MainMenu` di Build Settings dan aktifkan BGM + SFX hover/click di `MainMenu`.
