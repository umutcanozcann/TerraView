![TerraView](docs/logo.png)

# TerraView

A **3D map viewer and geospatial-analysis toolkit** for Windows. Plot KML/KMZ
data, import case coordinates, explore terrain relief and 3D buildings, draw
routes and shapes, and run visibility analysis — line-of-sight, viewshed and
terrain-aware sector coverage — on an interactive, multi-basemap map.

TerraView (renamed from MapsApp in v1.3.0) opens on a clean street map in English; a 3D satellite view with terrain
relief is one checkbox away whenever you need elevation and imagery. The sidebar
is a modern dark panel of **collapsible sections** that stay out of the way
until you need them.

| | |
|---|---|
| **Latest release** | [v1.3.0](../../releases/tag/v1.3.0) — `TerraView_1.3.0_Windows_x64.zip` |
| **Platform** | Windows 10 (1809+) / 11, x64, portable (no installer, no admin rights) |
| **Interface** | English / Turkish, switched at runtime, remembered across restarts |

---

## Screenshots

![Terrain-aware sector coverage on 3D relief](docs/screenshots/sector-cones-3d.png)
*Terrain-aware sector coverage on 3D relief: unobstructed sectors in green,
obstructed ones in red.*

![Sector Analysis controls](docs/screenshots/sector-panel.png)
*Sector Analysis controls: auto-draw cones, sector range, antenna height and
the terrain-obstacle (line-of-sight) option.*

![2D topographic relief](docs/screenshots/topo-relief.png)
*2D topographic relief (OpenTopoMap) for reading terrain without switching to 3D.*

![3D terrain mode](docs/screenshots/terrain-3d.png)
*3D terrain mode: relief with hillshade, elevation exaggeration and an
adjustable light direction.*

![Pins under sector cones](docs/screenshots/sector-cones-pins.png)
*Imported pins and an incident marker under sector cones on 3D terrain.*

![Drawn shapes over coverage](docs/screenshots/shape-coverage.png)
*Drawn shapes with labels: coverage analysis around a marked observation area.*

---

## Features

### Interface
- **Modern dark sidebar** with six collapsible sections — Layers, Time Filter,
  Map View, Drawing Style, 3D Terrain, Sector Analysis.
- **Bilingual EN/TR** with a runtime language switch in the status bar; the
  choice is saved and restored on restart.
- Status bar with live pin count, coordinate readout and language selector.

### Mapping and data
- **KML / KMZ import** with layered points, tracks and shapes; per-item
  visibility and deletion in the Drawings list.
- **UYAP HTS (`.xlsx`) coordinate import** — bring case coordinates straight in.
- **13 basemaps**: OpenStreetMap, OpenTopoMap, Esri Satellite / Street / Topo /
  Gray / NatGeo, CyclOSM, OSM Humanitarian, Wikimedia and the OpenFreeMap
  vector styles (Liberty, Bright, Positron).
- **Time filter** with a shift window for plotting data over time.
- Point styling, pin styles and per-layer visibility.

### 3D and terrain
- **3D on demand**: satellite imagery, terrain relief and a tilted camera with
  a single checkbox.
- **3D buildings** extruded from OpenStreetMap data.
- **Hillshade, fog and elevation exaggeration** controls; adjustable light
  direction and shadow intensity for realistic relief.
- Satellite 3D view (Esri imagery + terrain) as a one-click mode.

### Spatial analysis
- **Route drawing** and distance measurement between points.
- **Line-of-sight** and **viewshed (visibility)** analysis.
- **Terrain-aware sector coverage**: sector cones with range, antenna height
  and an optional terrain-obstacle (line-of-sight) test; candidate directions
  can be drawn as well.
- **Shape drawing with labels** for annotating areas on the map.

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

1. Download **`TerraView_1.3.0_Windows_x64.zip`** from
   [Releases](../../releases).
2. Extract the ZIP to any folder.
3. Run **`TerraView.exe`**.

The app is fully portable — everything it needs (WebView2 wrappers, SQLite, the
map UI under `WebFiles/`) sits next to the executable.

Verify the download:

```bat
certutil -hashfile TerraView_1.3.0_Windows_x64.zip SHA256
```

---

## Usage

- **Layers** — load `.kml` / `.kmz` files or UYAP HTS `.xlsx` sheets; toggle
  each layer in the list.
- **Time filter** — enable and set a range / shift window to plot data over time.
- **Map View** — switch basemaps, toggle visible pins, auto-frame and
  sun/moon light.
- **Drawing Style** — line colour, width, type, opacity, arrowheads, pin style;
  open Route Analysis.
- **3D Terrain** — 3D relief, satellite 3D, 3D buildings, shade tone, light
  direction and shadow intensity.
- **Sector Analysis** — auto-draw sector cones, range, antenna height and the
  terrain-obstacle option.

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

Proprietary — © HopeTech. All rights reserved. See [LICENSE](LICENSE): you may read the source and install and use the official release builds; copying, modification and redistribution require written permission.