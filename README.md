# 🇱🇰 Ocean Sentinel - Sri Lanka Maritime Command Center

**Ocean Sentinel** is an interactive web-based tactical dashboard and simulator designed to model a modern naval command room for the **Sri Lanka Navy**. The project integrates real-world GIS coordinates, telecommunication signals, and digital threat tracking around Colombo, Hambantota, and Trincomalee.

---

## 🚀 Key Features

*   **Premium Security Gateway**: Features a secure login intro gate displaying custom Sri Lankan OPV Indian Ocean artwork, paired with an animated SAT-link terminal decryption loader.
*   **🔊 Voice of the Commander (Speech API)**: Synthesizes real-time deliberate, authoritative voice instructions to announce link completions, operator actions, and critical restricted boundary violations.
*   **📡 Real-Time Telecommunication Telemetry**: Tracks radio carrier frequencies (VHF Channel 16), active Sat-Com transponders (Inmarsat-C/VSAT), signal strength dBs, and color-coded cryptographic encryption flags (AES-256 SECURE vs clear transmissions).
*   **🕒 Dual-Timezone Military Clocks**: Houses synchronized 24-hour clocks displaying both **Local Time** (SLST) and **Zulu Time** (Z) side-by-side.
*   **💬 Dynamic Radio Logs**: Prints periodic VHF bridge conversations, sweeps, port entry requests, and warning hails.
*   **🗺️ Interactive GIS Radar Overlay**: Uses Leaflet.js to chart vessel navigation, heading pointer dial gauge autopilot indicators, and real-time restricted military boundary breaching alerts.

---

## 🛠️ Technology Stack

*   **Frontend**: HTML5, Vanilla CSS3 (Custom Glassmorphic design), JavaScript (ES6+).
*   **GIS Engine**: Leaflet.js (Attributed Dark-Matter Tile Layers).
*   **Audio Feedback**: Native Web Speech API (`SpeechSynthesis`).
*   **Unity Alignment**: Includes C# dashboard integration templates (`ShipAgent.cs`, `FleetManager.cs`, `DashboardController.cs`) for syncing data models directly inside Unity 6.

https://lkmaritime.netlify.app/
