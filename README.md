# Crosshair

A tiny mouse crosshair for Windows. Built to see which **Excel row and column** the cursor is on **without clicking a cell**.

- Click-through and always on top
- Gap around the cursor so the cell under it stays visible
- Color, opacity, thickness, gap and hotkey are set from a small settings window (tray icon)
- Settings are saved to `Crosshair.ini` next to the exe
- Nothing to download: compiles with the C# compiler that ships with Windows (.NET Framework 4)
- ~10–15 MB RAM, near-zero CPU (does nothing while the mouse is still)

## Build

Put `Crosshair.cs` and `derle.bat` in the same folder and run `derle.bat`. `Crosshair.exe` appears next to them.

## Usage

- Default hotkey: **Ctrl+Alt+C** (show/hide) — changeable in Settings
- Double-click tray icon: Settings
- Right-click tray icon: Settings / Show-Hide / Exit
- Start with Windows: press Win+R, type `shell:startup`, put a shortcut to `Crosshair.exe` there

---

## Türkçe

Windows için çok hafif bir fare crosshair'i. Excel'de imlecin hangi satır ve sütunda olduğunu **hücreye tıklamadan** görmek için yazıldı.

- Tıklamaları engellemez, her zaman üstte durur
- İmlecin etrafı boş kalır
- Renk, opaklık, kalınlık, boşluk ve kısayol tepsi simgesindeki Ayarlar penceresinden değişir
- Ayarlar `Crosshair.ini` dosyasına kaydedilir
- Dışarıdan hiçbir şey indirmez; Windows'taki .NET Framework derleyicisiyle derlenir

**Derleme:** `Crosshair.cs` ve `derle.bat` aynı klasördeyken `derle.bat` dosyasını çalıştırın.

**Kullanım:** Varsayılan kısayol **Ctrl+Alt+C** (Ayarlar'dan değiştirilebilir). Tepsi simgesine çift tık = Ayarlar, sağ tık = menü.

## License

MIT
