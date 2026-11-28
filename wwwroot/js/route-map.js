/**
 * Route Planning Map
 * Leaflet-based interactive map for route planning with station selection
 */

let routeMap = null;
let routeStationsLayer = L.featureGroup();
let routeStationMarkers = new Map();
let selectedSourceMarker = null;
let selectedDestinationMarker = null;
let sourceStation = null;
let destinationStation = null;

// AQI category configuration
const ROUTE_AQI_CATEGORIES = {
    good: { min: 0, max: 50, color: '#2ecc71', label: 'Good' },
    satisfactory: { min: 51, max: 100, color: '#3498db', label: 'Satisfactory' },
    moderate: { min: 101, max: 200, color: '#f39c12', label: 'Moderate' },
    poor: { min: 201, max: 300, color: '#e74c3c', label: 'Poor' },
    'very-poor': { min: 301, max: 400, color: '#8b0000', label: 'Very Poor' },
    severe: { min: 401, max: 500, color: '#660000', label: 'Severe' },
    unavailable: { color: '#95a5a6', label: 'Data Unavailable' }
};

/**
 * Initialize the route map
 */
function initializeRouteMap() {
    if (typeof L === 'undefined') {
        console.error('Leaflet.js not loaded');
        return;
    }

    const mapContainer = document.getElementById('routeMap');
    if (!mapContainer) {
        console.error('Route map container not found');
        return;
    }

    // Initialize map centered on Delhi
    routeMap = L.map('routeMap').setView([28.6139, 77.2090], 11);

    // Add tile layer
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '© OpenStreetMap contributors',
        maxZoom: 18,
        minZoom: 9
    }).addTo(routeMap);

    // Add stations layer
    routeStationsLayer.addTo(routeMap);

    // Load stations
    loadRouteStations();

    // Bind dropdown change events
    setupStationDropdownHandlers();

    // Trigger map resize to fit container
    setTimeout(function() {
        if (routeMap) {
            routeMap.invalidateSize();
        }
    }, 100);

    // Handle window resize
    window.addEventListener('resize', function() {
        if (routeMap) {
            routeMap.invalidateSize(false);
        }
    });
}

/**
 * Setup station dropdown event handlers
 */
function setupStationDropdownHandlers() {
    const sourceSelect = document.querySelector('select[data-location-role="source"]');
    const destSelect = document.querySelector('select[data-location-role="destination"]');

    if (sourceSelect) {
        sourceSelect.addEventListener('change', function() {
            handleSourceStationSelected(this);
        });
    }

    if (destSelect) {
        destSelect.addEventListener('change', function() {
            handleDestinationStationSelected(this);
        });
    }
}

/**
 * Handle source station selection from dropdown
 */
function handleSourceStationSelected(selectElement) {
    const selectedOption = selectElement.options[selectElement.selectedIndex];

    if (!selectedOption.value) {
        // Deselect
        if (selectedSourceMarker) {
            routeMap.removeLayer(selectedSourceMarker);
            selectedSourceMarker = null;
        }
        sourceStation = null;
        updateRouteMapStatus();
        return;
    }

    const stationId = parseInt(selectedOption.value);
    const station = Array.from(routeStationMarkers.values()).find(item => item.station.id === stationId)?.station;

    if (station) {
        sourceStation = station;
        highlightSourceStation(station);
        centerMapOnStation(station);
        updateRouteMapStatus();
    }
}

/**
 * Handle destination station selection from dropdown
 */
function handleDestinationStationSelected(selectElement) {
    const selectedOption = selectElement.options[selectElement.selectedIndex];

    if (!selectedOption.value) {
        // Deselect
        if (selectedDestinationMarker) {
            routeMap.removeLayer(selectedDestinationMarker);
            selectedDestinationMarker = null;
        }
        destinationStation = null;
        updateRouteMapStatus();
        return;
    }

    const stationId = parseInt(selectedOption.value);
    const station = Array.from(routeStationMarkers.values()).find(item => item.station.id === stationId)?.station;

    if (station) {
        destinationStation = station;
        highlightDestinationStation(station);
        centerMapOnStations([sourceStation, station].filter(s => s));
        updateRouteMapStatus();
    }
}

/**
 * Load stations from API and display on map
 */
async function loadRouteStations() {
    try {
        const response = await fetch('/api/route/stations');
        if (!response.ok) {
            console.error('Failed to load stations:', response.status);
            // Fallback: use stations from dropdown if API fails
            loadStationsFromDropdown();
            return;
        }

        const stations = await response.json();
        if (stations && stations.length > 0) {
            displayRouteStations(stations);
        } else {
            console.warn('No stations returned from API');
            loadStationsFromDropdown();
        }
    } catch (error) {
        console.error('Error loading stations:', error);
        loadStationsFromDropdown();
    }
}

/**
 * Fallback: Load stations from dropdown options
 */
function loadStationsFromDropdown() {
    const sourceSelect = document.querySelector('select[data-location-role="source"]');
    if (!sourceSelect) return;

    const stations = [];
    Array.from(sourceSelect.options).forEach(option => {
        if (option.value && option.dataset.latitude && option.dataset.longitude) {
            stations.push({
                id: parseInt(option.value),
                name: option.dataset.name || option.textContent,
                stationName: option.dataset.name || option.textContent,
                latitude: parseFloat(option.dataset.latitude),
                longitude: parseFloat(option.dataset.longitude),
                aqiValue: null,
                aqiCategory: 'unavailable'
            });
        }
    });

    if (stations.length > 0) {
        displayRouteStations(stations);
    }
}

/**
 * Display stations on the route map
 */
function displayRouteStations(stations) {
    routeStationsLayer.clearLayers();
    routeStationMarkers.clear();

    stations.forEach(station => {
        const marker = createRouteStationMarker(station);
        routeStationsLayer.addLayer(marker);
        routeStationMarkers.set(station.id, { marker, station });
    });
}

/**
 * Create a marker for a station on route map
 */
function createRouteStationMarker(station) {
    const category = ROUTE_AQI_CATEGORIES[station.aqiCategory] || ROUTE_AQI_CATEGORIES.unavailable;
    const color = category.color;
    const darkerColor = darkenColor(color);

    // Create location pin SVG
    const svgPin = `
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 64" width="48" height="64">
            <defs>
                <filter id="shadow-route" x="-50%" y="-50%" width="200%" height="200%">
                    <feDropShadow dx="0" dy="2" stdDeviation="2" flood-opacity="0.3"/>
                </filter>
                <linearGradient id="route-grad-${station.id}" x1="0%" y1="0%" x2="100%" y2="100%">
                    <stop offset="0%" style="stop-color:${color};stop-opacity:1" />
                    <stop offset="100%" style="stop-color:${darkerColor};stop-opacity:1" />
                </linearGradient>
            </defs>
            <path d="M24 0 C10 0, 0 10, 0 24 C0 38, 24 64, 24 64 C24 64, 48 38, 48 24 C48 10, 38 0, 24 0" 
                  fill="url(#route-grad-${station.id})" stroke="${darkerColor}" stroke-width="1.5" filter="url(#shadow-route)"/>
            <circle cx="24" cy="18" r="10" fill="rgba(255, 255, 255, 0.2)" stroke="none"/>
            <text x="24" y="22" font-size="18" font-weight="bold" text-anchor="middle" fill="white" 
                  font-family="Arial, sans-serif">
                ${station.aqiValue !== null ? Math.round(station.aqiValue) : '?'}
            </text>
        </svg>
    `;

    const icon = L.divIcon({
        className: 'route-marker-pin',
        html: svgPin,
        iconSize: [48, 64],
        iconAnchor: [24, 64],
        popupAnchor: [0, -64],
        shadowSize: [0, 0]
    });

    const marker = L.marker([station.latitude, station.longitude], { icon });

    // Bind popup
    const popupContent = createRouteStationPopup(station);
    marker.bindPopup(popupContent, {
        maxWidth: 350,
        minWidth: 280,
        className: 'route-station-popup'
    });

    // Click handler - select station from map
    marker.on('click', function() {
        selectStationFromMap(station);
    });

    marker.on('mouseover', function() {
        this.openPopup();
        this.setZIndexOffset(1000);
    });

    marker.on('mouseout', function() {
        this.setZIndexOffset(0);
    });

    return marker;
}

/**
 * Select station from map click
 */
function selectStationFromMap(station) {
    // Determine if this is source or destination based on current selections
    if (!sourceStation) {
        selectSourceStationInDropdown(station);
    } else if (!destinationStation) {
        selectDestinationStationInDropdown(station);
    } else {
        // Both selected - prompt user or select source
        selectSourceStationInDropdown(station);
    }
}

/**
 * Select source station in dropdown
 */
function selectSourceStationInDropdown(station) {
    const sourceSelect = document.querySelector('select[data-location-role="source"]');
    if (sourceSelect) {
        sourceSelect.value = station.id;
        sourceSelect.dispatchEvent(new Event('change'));
    }
}

/**
 * Select destination station in dropdown
 */
function selectDestinationStationInDropdown(station) {
    const destSelect = document.querySelector('select[data-location-role="destination"]');
    if (destSelect) {
        destSelect.value = station.id;
        destSelect.dispatchEvent(new Event('change'));
    }
}

/**
 * Highlight source station on map
 */
function highlightSourceStation(station) {
    // Remove old marker
    if (selectedSourceMarker) {
        routeMap.removeLayer(selectedSourceMarker);
    }

    // Create teal/green source marker
    const sourceIcon = L.divIcon({
        className: 'route-marker-source',
        html: `<div style="width: 40px; height: 40px; background: #1abc9c; border: 3px solid #16a085; border-radius: 50%; display: flex; align-items: center; justify-content: center; color: white; font-weight: bold; box-shadow: 0 2px 8px rgba(0,0,0,0.3); font-size: 16px;">S</div>`,
        iconSize: [40, 40],
        iconAnchor: [20, 20],
        popupAnchor: [0, -20]
    });

    selectedSourceMarker = L.marker([station.latitude, station.longitude], { icon: sourceIcon });
    selectedSourceMarker.bindPopup(`<strong>${station.name}</strong><br/>Source Station`);
    routeMap.addLayer(selectedSourceMarker);
    selectedSourceMarker.bringToFront();
}

/**
 * Highlight destination station on map
 */
function highlightDestinationStation(station) {
    // Remove old marker
    if (selectedDestinationMarker) {
        routeMap.removeLayer(selectedDestinationMarker);
    }

    // Create red destination marker
    const destIcon = L.divIcon({
        className: 'route-marker-destination',
        html: `<div style="width: 40px; height: 40px; background: #e74c3c; border: 3px solid #c0392b; border-radius: 50%; display: flex; align-items: center; justify-content: center; color: white; font-weight: bold; box-shadow: 0 2px 8px rgba(0,0,0,0.3); font-size: 16px;">D</div>`,
        iconSize: [40, 40],
        iconAnchor: [20, 20],
        popupAnchor: [0, -20]
    });

    selectedDestinationMarker = L.marker([station.latitude, station.longitude], { icon: destIcon });
    selectedDestinationMarker.bindPopup(`<strong>${station.name}</strong><br/>Destination Station`);
    routeMap.addLayer(selectedDestinationMarker);
    selectedDestinationMarker.bringToFront();
}

/**
 * Center map on a single station
 */
function centerMapOnStation(station) {
    if (routeMap) {
        routeMap.setView([station.latitude, station.longitude], 13);
    }
}

/**
 * Center map on multiple stations
 */
function centerMapOnStations(stations) {
    if (!routeMap || stations.length === 0) return;

    if (stations.length === 1) {
        centerMapOnStation(stations[0]);
        return;
    }

    const bounds = L.latLngBounds();
    stations.forEach(station => {
        bounds.extend(L.latLng(station.latitude, station.longitude));
    });

    routeMap.fitBounds(bounds, { padding: [50, 50] });
}

/**
 * Create popup content for route station
 */
function createRouteStationPopup(station) {
    const category = ROUTE_AQI_CATEGORIES[station.aqiCategory] || ROUTE_AQI_CATEGORIES.unavailable;
    const aqiDisplay = station.aqiValue !== null ? `<strong>${Math.round(station.aqiValue)}</strong>` : 'Data Unavailable';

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
                <small><strong>Pollutants:</strong></small>
                ${pollutantsHtml}
            </div>
            <div class="route-station-actions mt-2">
                <button class="btn btn-sm btn-primary" onclick="selectSourceStationInDropdown({id:${station.id}, name:'${station.name}'})">Set as Source</button>
                <button class="btn btn-sm btn-danger" onclick="selectDestinationStationInDropdown({id:${station.id}, name:'${station.name}'})">Set as Destination</button>
            </div>
        </div>
    `;
}

/**
 * Update route map status
 */
function updateRouteMapStatus() {
    const statusEl = document.getElementById('routeMapStatus');
    if (!statusEl) return;

    if (sourceStation && destinationStation) {
        statusEl.innerHTML = `
            <span>✓</span>
            <strong>Route ready</strong>
            <small>From <strong>${sourceStation.name}</strong> to <strong>${destinationStation.name}</strong></small>
        `;
        statusEl.classList.add('ready');
    } else if (sourceStation || destinationStation) {
        statusEl.innerHTML = `
            <span>⤳</span>
            <strong>Select destination</strong>
            <small>${sourceStation ? `Starting from ${sourceStation.name}` : 'Choose a starting point'}</small>
        `;
        statusEl.classList.remove('ready');
    } else {
        statusEl.innerHTML = `
            <span>🗺</span>
            <strong>Select a starting point and destination</strong>
            <small>Click stations on the map or use dropdowns</small>
        `;
        statusEl.classList.remove('ready');
    }
}

/**
 * Darken a hex color
 */
function darkenColor(color) {
    const c = color.substring(1);
    const num = parseInt(c, 16);
    const col = (num & 0x00FFFFFF)
        .toString(16)
        .toUpperCase()
        .padStart(6, '0');
    const darker = Math.floor(parseInt(col, 16) * 0.7)
        .toString(16)
        .padStart(6, '0');
    return "#" + darker;
}

/**
 * Initialize on DOM ready
 */
document.addEventListener('DOMContentLoaded', function() {
    setTimeout(initializeRouteMap, 100);
});

// Re-initialize map on window resize
window.addEventListener('resize', function() {
    if (routeMap) {
        routeMap.invalidateSize();
    }
});
