/**
 * Delhi Air Quality Monitoring Map
 * Leaflet-based interactive map for visualizing air quality stations
 */

let delhiMap = null;
let stationsLayer = L.featureGroup();
let stationMarkers = new Map(); // Store markers by station ID for easy lookup

// AQI category configuration
const AQI_CATEGORIES = {
    good: { min: 0, max: 50, color: '#2ecc71', label: 'Good' },
    satisfactory: { min: 51, max: 100, color: '#3498db', label: 'Satisfactory' },
    moderate: { min: 101, max: 200, color: '#f39c12', label: 'Moderate' },
    poor: { min: 201, max: 300, color: '#e74c3c', label: 'Poor' },
    'very-poor': { min: 301, max: 400, color: '#8b0000', label: 'Very Poor' },
    severe: { min: 401, max: 500, color: '#660000', label: 'Severe' },
    unavailable: { color: '#95a5a6', label: 'Data Unavailable' }
};

/**
 * Initialize the Leaflet map
 */
function initializeDelhiMap() {
    // Check if Leaflet is available
    if (typeof L === 'undefined') {
        console.error('Leaflet.js not loaded');
        return;
    }

    const mapContainer = document.getElementById('delhiStationMap');
    if (!mapContainer) {
        console.error('Map container not found');
        return;
    }

    // Initialize map centered on Delhi
    delhiMap = L.map('delhiStationMap').setView([28.6139, 77.2090], 11);

    // Add tile layer
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '© OpenStreetMap contributors',
        maxZoom: 18,
        minZoom: 9
    }).addTo(delhiMap);

    // Add stations layer to map
    stationsLayer.addTo(delhiMap);

    // Load and display stations
    loadStations();
}

/**
 * Load stations from API and display on map
 */
async function loadStations() {
    try {
        const response = await fetch('/api/dashboard/stations');
        if (!response.ok) {
            console.error('Failed to load stations:', response.status);
            return;
        }

        const stations = await response.json();
        displayStations(stations);

        // Fit map bounds to all stations
        if (stations.length > 0) {
            fitMapToStations(stations);
        }
    } catch (error) {
        console.error('Error loading stations:', error);
    }
}

/**
 * Display stations on the map
 */
function displayStations(stations) {
    // Clear existing markers
    stationsLayer.clearLayers();
    stationMarkers.clear();

    stations.forEach(station => {
        const marker = createStationMarker(station);
        stationsLayer.addLayer(marker);
        stationMarkers.set(station.id, { marker, station });
    });
}

/**
 * Create a marker for a station
 */
function createStationMarker(station) {
    const category = AQI_CATEGORIES[station.aqiCategory] || AQI_CATEGORIES.unavailable;
    const color = category.color;
    const darkerColor = darkenColor(color);

    // Create custom location pin icon with AQI category color
    const svgPin = `
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 64" width="48" height="64">
            <!-- Pin shadow for depth -->
            <defs>
                <filter id="shadow" x="-50%" y="-50%" width="200%" height="200%">
                    <feDropShadow dx="0" dy="2" stdDeviation="2" flood-opacity="0.3"/>
                </filter>
                <linearGradient id="grad-${station.id}" x1="0%" y1="0%" x2="100%" y2="100%">
                    <stop offset="0%" style="stop-color:${color};stop-opacity:1" />
                    <stop offset="100%" style="stop-color:${darkerColor};stop-opacity:1" />
                </linearGradient>
            </defs>
            <!-- Main pin body -->
            <path d="M24 0 C10 0, 0 10, 0 24 C0 38, 24 64, 24 64 C24 64, 48 38, 48 24 C48 10, 38 0, 24 0" 
                  fill="url(#grad-${station.id})" stroke="${darkerColor}" stroke-width="1.5" filter="url(#shadow)"/>
            <!-- Inner ring for depth -->
            <circle cx="24" cy="18" r="10" fill="rgba(255, 255, 255, 0.2)" stroke="none"/>
            <!-- AQI value in center -->
            <text x="24" y="22" font-size="18" font-weight="bold" text-anchor="middle" fill="white" 
                  font-family="Arial, sans-serif" text-shadow="0 1px 2px rgba(0,0,0,0.5)">
                ${station.aqiValue !== null ? Math.round(station.aqiValue) : '?'}
            </text>
        </svg>
    `;

    const icon = L.divIcon({
        className: 'aqi-marker-pin',
        html: svgPin,
        iconSize: [48, 64],
        iconAnchor: [24, 64],  // Bottom center of the pin
        popupAnchor: [0, -64], // Popup appears above pin
        shadowSize: [0, 0]
    });

    const marker = L.marker([station.latitude, station.longitude], { icon });

    // Create popup content
    const popupContent = createPopupContent(station);
    marker.bindPopup(popupContent, {
        maxWidth: 350,
        minWidth: 280,
        className: 'station-popup'
    });

    // Highlight on hover
    marker.on('mouseover', function() {
        this.openPopup();
        this.setZIndexOffset(1000); // Bring to front
    });

    marker.on('mouseout', function() {
        this.setZIndexOffset(0); // Reset z-index
    });

    // Click handler for station details
    marker.on('click', function() {
        selectStation(station);
    });

    return marker;
}

/**
 * Create popup content for a station
 */
function createPopupContent(station) {
    const category = AQI_CATEGORIES[station.aqiCategory] || AQI_CATEGORIES.unavailable;
    const aqiDisplay = station.aqiValue !== null ? `<strong>${Math.round(station.aqiValue)}</strong>` : 'Data Unavailable';
    const lastUpdated = station.recordedAt ? new Date(station.recordedAt).toLocaleString() : 'Never';

    let pollutantsHtml = '<div class="pollutants-grid">';

    const pollutants = [
        { name: 'PM2.5', value: station.pm25, unit: 'μg/m³' },
        { name: 'PM10', value: station.pm10, unit: 'μg/m³' },
        { name: 'NO₂', value: station.no2, unit: 'ppb' },
        { name: 'SO₂', value: station.so2, unit: 'ppb' },
        { name: 'CO', value: station.co, unit: 'ppm' },
        { name: 'O₃', value: station.o3, unit: 'ppb' },
        { name: 'NH₃', value: station.nh3, unit: 'ppb' }
    ];

    pollutants.forEach(p => {
        const valueDisplay = p.value !== null ? `${p.value.toFixed(2)}` : 'N/A';
        pollutantsHtml += `<div class="pollutant-item"><small>${p.name}</small><br><span>${valueDisplay}</span></div>`;
    });
    pollutantsHtml += '</div>';

    return `
        <div class="station-popup-content">
            <h5>${station.name}</h5>
            <p class="station-location"><small>${station.area}, ${station.city}</small></p>
            <div class="aqi-display">
                <div class="aqi-value" style="border-left: 4px solid ${category.color};">
                    <div class="aqi-number">${aqiDisplay}</div>
                    <div class="aqi-category" style="color: ${category.color};">${category.label}</div>
                </div>
            </div>
            <div class="pollutants-section">
                <small><strong>Pollutants (μg/m³):</strong></small>
                ${pollutantsHtml}
            </div>
            <div class="station-meta">
                <small><strong>Last Updated:</strong> ${lastUpdated}</small>
                ${station.stationCode ? `<br><small><strong>Code:</strong> ${station.stationCode}</small>` : ''}
            </div>
            <button class="btn btn-sm btn-primary mt-2" onclick="viewStationDetails(${station.id})">View Details</button>
        </div>
    `;
}

/**
 * Darken a hex color for border effect
 */
function darkenColor(color) {
    const c = color.substring(1);
    const num = parseInt(c, 16);
    const amt = 30;
    const usePound = true;
    const col = (num & 0x00FFFFFF)
        .toString(16)
        .toUpperCase()
        .padStart(6, '0');
    const darker = Math.floor(parseInt(col, 16) * 0.7)
        .toString(16)
        .padStart(6, '0');
    return (usePound ? "#" : "") + darker;
}

/**
 * Fit map bounds to contain all stations
 */
function fitMapToStations(stations) {
    if (stations.length === 0) return;

    const bounds = L.latLngBounds();
    stations.forEach(station => {
        bounds.extend(L.latLng(station.latitude, station.longitude));
    });

    // Add padding
    delhiMap.fitBounds(bounds, { padding: [50, 50] });
}

/**
 * Select a station (highlight and scroll to details)
 */
function selectStation(station) {
    // Highlight marker
    stationMarkers.forEach((item, id) => {
        if (id === station.id) {
            item.marker.setZIndexOffset(1000);
            item.marker.openPopup();
        } else {
            item.marker.setZIndexOffset(0);
            item.marker.closePopup();
        }
    });

    // Scroll to station details if available
    const detailsElement = document.querySelector(`[data-station-id="${station.id}"]`);
    if (detailsElement) {
        detailsElement.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        detailsElement.classList.add('highlighted');
        setTimeout(() => detailsElement.classList.remove('highlighted'), 2000);
    }
}

/**
 * View full station details (can be extended later)
 */
function viewStationDetails(stationId) {
    console.log('View details for station:', stationId);
    // Navigate to station details page or open modal
}

/**
 * Search for stations by name or area
 */
function searchStations(query) {
    if (!query.trim()) {
        displayStations(Array.from(stationMarkers.values()).map(item => item.station));
        return;
    }

    const filtered = Array.from(stationMarkers.values())
        .filter(item => {
            const station = item.station;
            const searchStr = `${station.name} ${station.area} ${station.city}`.toLowerCase();
            return searchStr.includes(query.toLowerCase());
        })
        .map(item => item.station);

    // Clear and show only matching stations
    stationsLayer.clearLayers();
    filtered.forEach(station => {
        const marker = createStationMarker(station);
        stationsLayer.addLayer(marker);
    });

    if (filtered.length > 0) {
        fitMapToStations(filtered);
    }
}

/**
 * Update map when window resizes
 */
function resizeMap() {
    if (delhiMap) {
        delhiMap.invalidateSize();
    }
}

/**
 * Initialize on DOM ready
 */
document.addEventListener('DOMContentLoaded', function() {
    // Give Leaflet time to initialize if needed
    setTimeout(initializeDelhiMap, 100);
});

// Re-initialize map on window resize
window.addEventListener('resize', resizeMap);
