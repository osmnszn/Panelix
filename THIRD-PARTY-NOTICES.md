# Third-party notices

Panelix itself is licensed under the GNU General Public License v3.0 or later (see `LICENSE`).

The libraries below are distributed unmodified in `lib/` and embedded into `Panelix.exe` at build time. Each keeps its own license.

| Component | Version | Author | License | Source |
|---|---|---|---|---|
| LibreHardwareMonitorLib | 0.9.6 | LibreHardwareMonitor contributors | MPL-2.0 | https://github.com/LibreHardwareMonitor/LibreHardwareMonitor |
| RAMSPDToolkit-NDD | 1.4.2 | Florian K. (Blacktempel) | MPL-2.0 | https://github.com/Blacktempel |
| DiskInfoToolkit | 1.1.2 | Florian K. (Blacktempel) | MPL-2.0 | https://github.com/Blacktempel |
| BlackSharp.Core | 1.0.7 | Florian K. (Blacktempel) | MPL-2.0 | https://github.com/Blacktempel |
| HidSharp | 2.6.4 | James F. Bellinger | Apache-2.0 | http://software.seekye.com/hidsharp |
| System.Buffers | 4.6.1 | Microsoft Corporation | MIT | https://github.com/dotnet/maintenance-packages |
| System.Memory | 4.6.3 | Microsoft Corporation | MIT | https://github.com/dotnet/maintenance-packages |
| System.Numerics.Vectors | 4.6.1 | Microsoft Corporation | MIT | https://github.com/dotnet/maintenance-packages |
| System.Runtime.CompilerServices.Unsafe | 6.1.2 | Microsoft Corporation | MIT | https://github.com/dotnet/maintenance-packages |

The source code of the MPL-2.0 files is available at the addresses above. Panelix does not modify them.

License texts:
- MPL-2.0: https://www.mozilla.org/MPL/2.0/
- Apache-2.0: https://www.apache.org/licenses/LICENSE-2.0
- MIT: https://opensource.org/licenses/MIT

## Reference implementation

The serial protocol for the 5" "Rev C" screen was written with [turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python) by Matthieu Houdebine and contributors (GPL-3.0) as a reference.

## Online services

Panelix uses these only when the "Internet" switch is on in Settings and the current theme needs them:

- Weather: [open-meteo.com](https://open-meteo.com) (data under CC BY 4.0)
- Album art: Apple iTunes Search (the artist and song title are sent)
- PawnIO driver: [github.com/namazso](https://github.com/namazso). The installer is downloaded only when the user asks for it.

The same notice is shown in the program under Settings → Licenses.
