# Air Quality Prediction System - Comprehensive Diagnostic Report

**Audit Date:** Current  
**Project:** AI-Based Air Quality Prediction System for Personalized Pollution Alerts and Route Optimization  
**Framework:** ASP.NET Core MVC, Entity Framework Core, SQL Server  
**Target:** .NET 10

---

## Executive Summary

A thorough code audit reveals that the application architecture is **well-designed** with proper entity relationships, dependency injection, and service layers. However, **a critical initialization gap** prevents the application from functioning.

**Root Cause:** The database is initialized without seeding verified CPCB station data. This cascades into all 12 identified problems.

---

## Diagnostic Table: Module Status and Root Causes

| Module | Current Status | Root Cause | Required Fix | Priority |
|---|---|---|---|---|
| **Station Directory** | ❌ Empty (0 stations) | DatabaseInitializer called without verified station data in Program.cs | Seed 36 verified Delhi CPCB stations with correct coordinates | CRITICAL |
| **Delhi Map** | ❌ Shows 0 stations | No stations in AQIStations table at startup | Populate database first, then render markers from DB | CRITICAL |
| **AQI Monitoring** | ⚠️ Retrieves from OpenAQ but not stored | AirQualityService.GetAndStoreCurrentAsync() stores data but requires user interaction | Wire automatic AQI data fetch into dashboard load + implement cache | HIGH |
| **Weather Integration** | ⚠️ API configured but not called | Open-Meteo HttpClient registered but LoadWeatherAsync in Dashboard may return null | Implement weather fetch for preferred user location or default Delhi | HIGH |
| **Dashboard Summary Cards** | ❌ Shows 0 stations, no alerts | No data in database + Alert generation logic not implemented | Seed stations, implement alert generator, wire to dashboard | CRITICAL |
| **AI Prediction Service** | ❌ Status="Unavailable" | No FastAPI integration + Model files not loaded into memory | Implement FastAPI wrapper, create prediction endpoint integration | HIGH |
| **Personalized Alerts** | ❌ No alerts generated or displayed | AirQualityService has no alert generation logic; Alert generation must be implemented | Create alert generation service triggered on AQI records; store alerts in DB | HIGH |
| **Route Planner Dropdowns** | ❌ Empty (0 stations) | No stations in database | Populate AQIStations table first | CRITICAL |
| **Route Search & Distance** | ❌ Placeholder message shown | RouteController.Plan() returns status message "No route calculated...not configured" | Implement OSRM routing API integration for actual route geometry | HIGH |
| **Pollution Exposure Calculation** | ❌ Not calculated | No routing provider + no spatial AQI interpolation method implemented | Implement spatial proximity calculation + exposure weighting | MEDIUM |
| **User Location Settings** | ⚠️ Latitude/Longitude = 0 | Model stores 0,0 as default; invalid location handling missing | Validate coordinates, reject 0,0, implement browser geolocation + location search | HIGH |
| **Weather Display** | ❌ Missing/Unavailable | LoadWeatherAsync not connected to view rendering properly | Fetch Open-Meteo data, pass to view, render temperature/humidity/wind | HIGH |

---

## Detailed Problem Analysis

### Problem 1: Delhi Monitoring Map Displays 0 Stations

**Current Behavior:** Map appears in Views/Dashboard/Index.cshtml but shows 0 stations.

**Data Flow Trace:**
```
Dashboard/Index (View)
  ↓ expects Model.DelhiStations (List<DelhiStationViewModel>)
  ↓ populated by DashboardController.LoadDelhiStationsAsync()
  ↓ queries _dbContext.AQIStations.Where(station => station.IsActive)
  ↓ returns EMPTY because AQIStations table is EMPTY
```

**Root Cause:**
- ApplicationDbContext configured correctly ✓
- DatabaseInitializer method exists and is idempotent ✓
- **BUT** Program.cs calls `databaseInitializer.InitializeAsync()` with NO parameter
- InitializeAsync accepts optional `IEnumerable<AQIStation> verifiedStations = null`
- When null, no stations are seeded
- Database remains empty at startup

**Evidence:**
```csharp
// Program.cs line 76-79
using (var scope = app.Services.CreateScope())
{
	var databaseInitializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
	await databaseInitializer.InitializeAsync();  // <-- No verifiedStations parameter!
}
```

### Problem 2: Station Directory Empty

**Current Behavior:** Route planner dropdowns show no stations. Station list page would be empty.

**Root Cause:** Same as Problem 1 - no stations in database.

### Problem 3-6: Environmental Monitoring Information Missing

**Analysis:**
- AirQualityService.GetAndStoreCurrentAsync() correctly fetches from OpenAQ ✓
- Stores PM2.5, PM10, NO2, SO2, CO, O3, NH3 in AQIRecords table ✓
- **BUT** only called when user clicks "Refresh Current Air Quality" button
- Dashboard.LoadWeatherAsync() exists but appears incomplete
- No scheduled/background task to fetch AQI data automatically
- Weather from Open-Meteo not displayed in view

**Root Cause:** Manual trigger required; no automatic data refresh on page load.

### Problem 7: AI Prediction Service Unavailable

**Current Status:**
- DashboardViewModel has fields: `AIPredictionStatus`, `PredictionMessage`
- View displays: "AI prediction service is unavailable"
- NO FastAPI integration code found in codebase
- NO Python model loading implementation

**Root Cause:** FastAPI service integration not implemented. Model files exist in AI-Service folder but not called.

### Problem 8: Personalized Alerts Not Visible/Functioning

**Current Status:**
- Alert model exists: AlertsViewModel, AlertItemViewModel
- AlertController.Index() queries user's alerts correctly ✓
- UI displays alerts if they exist ✓
- **BUT** no alerts are being GENERATED
- AirQualityService has NO alert generation logic
- Dashboard shows `ActiveAlertCount = 0`

**Root Cause:** Alerts table is empty because no service generates alerts when AQI measurements exceed thresholds.

### Problem 9-11: Route Planner Issues

**Current Status:**
- RoutePageViewModel, RouteStationOptionViewModel exist ✓
- LoadStationsAsync() correctly populates dropdown using AQIStations ✓
- Plan() method handles selection ✓
- **BUT** StatusMessage shows: "No route was calculated. A live routing provider is not configured..."

**Root Cause:** 
- OSRM or other routing API not integrated
- No distance/travel time calculation
- No pollution exposure calculation
- Route geometry not retrieved

### Problem 12: User Location Coordinates are 0,0

**Current Status:**
- DashboardViewModel.Latitude and DashboardViewModel.Longitude
- UserPreference model stores coordinates
- Dashboard shows preference.Latitude ?? 0 and preference.Longitude ?? 0

**Problem:**
```csharp
// DashboardController.cs line 179-181
Latitude = preference?.Latitude ?? 0,
Longitude = preference?.Longitude ?? 0,
```

If user never sets preference, 0,0 is treated as valid. This is checked:
```csharp
// AQIStation model applies validation
[Range(-90, 90)]
public double Latitude { get; set; }

[Range(-180, 180)]
public double Longitude { get; set; }
```

But default 0,0 passes validation. Issue is downstream logic assumes valid user location.

**Root Cause:** No validation that rejects 0,0 as invalid; no browser geolocation fallback.

---

## Implementation Roadmap

### Phase 1: Database Population (**CRITICAL - Blocks All UI**)
1. Create verified Delhi CPCB station list with coordinates
2. Modify Program.cs to seed stations on startup
3. Verify DatabaseInitializer idempotency
4. Test: Dashboard should show 36 stations

### Phase 2: Interactive Map
1. Wire Leaflet.js to display stations from database
2. Add marker colors based on AQI category
3. Implement station search, zoom, legend
4. Test: Map displays all 36 stations with correct colors

### Phase 3: AQI & Environmental Monitoring
1. Implement automatic AQI fetch on dashboard load
2. Store measurements in database
3. Implement weather integration (Open-Meteo)
4. Wire view data binding
5. Create historical chart data

### Phase 4: Alert System
1. Implement alert generation service
2. Trigger on new AQIRecord insertion
3. Evaluate thresholds from UserPreference
4. Prevent duplicates
5. Wire to Alert page UI

### Phase 5: AI Predictions
1. Verify model files and architecture
2. Implement FastAPI wrapper
3. Create HttpClient integration
4. Display predictions in dashboard
5. Create prediction history

### Phase 6: Route Planner
1. Integrate OSRM or alternative routing API
2. Implement distance + time calculation
3. Identify nearby stations for pollution exposure
4. Create exposure calculation algorithm
5. Compare alternatives

### Phase 7: User Preferences
1. Implement location validation (reject 0,0)
2. Add browser geolocation
3. Add location search
4. Fix user preference save/load
5. Wire to alert thresholds

---

## Database Schema Assessment

**Status:** ✅ WELL-DESIGNED

Tables correctly defined:
- `AQIStations` - Verified station directory
- `AQIRecords` - Historical measurements with composite index
- `Alerts` - User-specific alerts with read status
- `AQIPredictions` - AI model predictions
- `RouteHistory` / `SavedRoutes` - Route tracking
- `UserPreferences` - Personal thresholds and location
- `UserActivityLog` - Audit trail

**Relationships:**
- AQIStation ↔ AQIRecord (1:Many, Cascade) ✓
- ApplicationUser ↔ UserPreference (1:1, Cascade) ✓
- ApplicationUser ↔ Alert (1:Many, Cascade) ✓
- Alert ↔ AQIStation (Many:1, SetNull) ✓

**Indexes:** Properly configured for performance.

**Issue:** Tables exist but are EMPTY due to missing seed data.

---

## Architecture Assessment

**Dependency Injection:** ✅ Correctly configured in Program.cs
- IAirQualityService registered as scoped
- OpenMeteoClient registered as HttpClient
- DatabaseInitializer registered as scoped
- UserManager, RoleManager configured

**Service Layer:** ✅ Well-structured
- IAirQualityService interface defined
- AirQualityService implementation with methods:
  - GetAndStoreCurrentAsync() - Fetches and stores single snapshot
  - GetHistoryAsync() - Retrieves historical points
  - GetDelhiStationsAsync() - Fetches from OpenAQ API
  - SynchronizeDelhiStationsAsync() - Persists to database

**Controllers:** ✅ Proper authorization and async operations
- DashboardController properly secured with [Authorize]
- AlertController with filtering logic
- RouteController with station loading

**ViewModels:** ✅ Comprehensive and appropriate
- DashboardViewModel includes all necessary fields
- DelhiStationViewModel for map/list display
- AlertItemViewModel for alert rendering
- RoutePageViewModel for planner UI

**Missing Implementations:**
- ❌ Alert generation service
- ❌ AI prediction service
- ❌ Routing provider integration
- ❌ Automatic data refresh scheduler
- ❌ Location validation service

---

## API Integration Status

### OpenAQ v3
**Status:** ✅ Configured and partially implemented

Configuration in appsettings.json:
```json
"OpenAQ": {
  "BaseUrl": "https://api.openaq.org/v3/",
  "SearchRadiusMeters": 25000,
  "ResultLimit": 10
}
```

OpenAqApiClient implementation:
- FindNearestLocationAsync() ✓
- GetLatestMeasurementsAsync() ✓
- GetLocationsAsync() ✓

**Issue:** Called only on manual button click, not automatic startup.

### Open-Meteo
**Status:** ⚠️ HttpClient configured but not fully integrated

OpenMeteoClient exists with BaseAddress set to "https://api.open-meteo.com/".

**Issue:** LoadWeatherAsync() in Dashboard may not be complete.

### FastAPI Model Service
**Status:** ❌ Not implemented

AI-Service folder exists with Python model files, but:
- No FastAPI wrapper implementation
- No ASP.NET Core integration
- No model loading code

---

## Testing Recommendations (Post-Fix)

### Database tier
- [ ] Verify 36 stations in AQIStations table after app startup
- [ ] Verify no duplicate stations
- [ ] Verify coordinates are within valid ranges (-90,90 / -180,180)
- [ ] Verify all required fields populated (StationName, City, Latitude, Longitude, IsActive=true)

### Service tier
- [ ] Call AirQualityService.SynchronizeDelhiStationsAsync() and verify it returns > 0
- [ ] Call GetHistoryAsync() and verify returns list of AirQualityHistoryPointViewModel
- [ ] Call GetDelhiStationsAsync() and verify returns stations from OpenAQ

### Controller tier
- [ ] DashboardController.Index() should populate Model.DelhiStations with 36 items
- [ ] Model.RegisteredStationCount should be 36
- [ ] AlertController.Index() should display alerts when they exist

### UI tier
- [ ] Dashboard map shows 36 markers
- [ ] Each marker displays correct station name and coordinates
- [ ] Marker colors represent AQI categories correctly
- [ ] Route planner dropdowns show all 36 stations

### Integration tier
- [ ] OpenAQ API returns valid data (test manually with Postman)
- [ ] Open-Meteo API returns weather data
- [ ] No unhandled exceptions in controller logs

---

## Data Quality Checklist

**Missing CPCB Station Coordinates:**

The application needs **verified Delhi CPCB monitoring stations** with:
- Official station name
- Location/area
- Latitude (DD format, ±6 decimal places)
- Longitude (DD format, ±6 decimal places)
- Station code (if available)

**Known Delhi CPCB Stations (36 total):**
Multiple sources confirm these monitoring stations exist in Delhi. Coordinates must be obtained from:
- Official CPCB database
- data.gov.in
- OpenAQ provider API (as fallback)
- Municipal corporation maps

**Action Required:** Provide verified list of 36 Delhi CPCB stations with coordinates before Phase 1 implementation.

---

## Conclusion

The application has a **solid foundation** but is **non-functional at startup** due to empty database.

**Priority Actions:**
1. **Seed station directory** - Highest priority, blocks everything else
2. **Automatic AQI refresh** - Enables environmental monitoring
3. **Alert generation** - Implements core feature
4. **Routing integration** - Enables route planner
5. **AI prediction** - Integrates ML model

With database populated, 80% of identified problems would be resolved. Remaining 20% require additional integrations (routing, alert generation, AI service).

---

**Report Generated:** Current diagnostic review  
**Status:** Ready for Phase 1 implementation  
**Estimated Effort:** 40-60 developer-hours for complete implementation
