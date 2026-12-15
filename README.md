# MapsApp

A **3D map viewer and geospatial-analysis toolkit** for Windows. Plot KML/KMZ
data, import coordinates, explore terrain and 3D buildings, draw routes, and run
visibility (viewshed / line-of-sight) analysis — all on an interactive,
satellite-backed map.

MapsApp opens **straight into a 3D satellite view** with terrain relief, so
elevation and imagery are visible from the first second.

> **Status:** portable Windows app. Download the ZIP from
> [Releases](../../releases), extract, and run `MapsApp.exe`. No installer, no
> admin rights.

---

## Features

### 3D and terrain
- **Auto-enabled 3D on launch** — satellite imagery, terrain relief and a tilted
  (45°) camera, applied automatically once the map is ready.
- **3D buildings** extruded from OpenStreetMap data.
- **Hillshade, fog and elevation exaggeration** controls for realistic relief.
- Satellite 3D view (Esri imagery + terrain) as a one-click mode.

### Mapping and data
- **KML / KMZ import** with layered points, tracks and shapes.
- **UYAP HTS (`.xlsx`) coordinate import** — bring case coordinates straight in.
- **Multiple basemaps:** OpenStreetMap, Esri Satellite, OpenTopoMap and more.
- Point styling, filtering and per-layer visibility.

### Spatial analysis
- **Route drawing** and distance measurement between points.
- **Line-of-sight** and **viewshed (visibility)** analysis.
- **Terrain-aware** sector and obstacle analysis for field planning.
- Distance and area measurement tools.

---

## Requirements

| | |
|---|---|
| **OS** | Windows 10 (1809+) / 11, **x64** |
| **Runtime** | .NET Framework 4.8 (built into Windows 10/11) |
| **WebView** | Microsoft Edge WebView2 runtime (preinstalled on most Windows 10/11 systems) |
| **Network** | Internet connection for map tiles and basemaps |

> **SmartScreen:** the app is **not code-signed**. On first run Windows may show
> a SmartScreen prompt — choose **More info → Run anyway**.

---

## Installation

1. Download **`MapsApp_1.0.0_Windows_x64.zip`** from
   [Releases](../../releases).
2. Extract the ZIP to any folder.
3. Run **`MapsApp.exe`**.

The app is fully portable — everything it needs (WebView2 wrappers, SQLite, the
map UI under `WebFiles/`) sits next to the executable.

---

## Usage

- **File → Open** — load a `.kml` / `.kmz` file or a UYAP HTS `.xlsx` sheet.
- **Side panel** — toggle 3D terrain, satellite imagery and 3D buildings; switch
  basemaps from the style dropdown.
- **Tools panel** — draw routes, run viewshed / line-of-sight, and measure
  distances and areas.

---

## Building from source

- **Visual Studio 2022** (or MSBuild) with the **.NET Framework 4.8** targeting
  pack.
- Restore and build:

  ```bat
  msbuild MapsApp.csproj -t:restore
  msbuild MapsApp.csproj -p:Configuration=Release -p:Platform=x64
  ```

- Output: `bin\x64\Release\MapsApp.exe` plus the `WebFiles\` folder (copy both
  together).

---

## Tech stack

| Layer | Technology |
|---|---|
| App | C# / .NET Framework 4.8, Windows Forms |
| Host | Microsoft Edge **WebView2** (hosts the map UI) |
| Map render | **MapLibre GL JS** + **deck.gl** + **turf.js** (`WebFiles/index.html`) |
| Local data | **System.Data.SQLite** (KML/HTS caching) |

---

## Privacy

MapsApp runs locally. Your KML/KMZ/HTS files stay on your machine; only map
tiles are fetched from public tile servers. No telemetry, no accounts.

---

## License

Proprietary — © HopeTech. All rights reserved. *(Add a license file if you intend
to open-source this project.)*