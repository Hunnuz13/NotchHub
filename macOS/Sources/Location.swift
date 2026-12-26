import Foundation
import CoreLocation

final class LocationProvider: NSObject, ObservableObject, CLLocationManagerDelegate {
    static let shared = LocationProvider()

    @Published var coordinate: CLLocationCoordinate2D?
    @Published var city: String?
    @Published var status = ""
    /// Location access was refused or is restricted
    @Published var denied = false

    private let manager = CLLocationManager()
    private var lastUpdate: Date?
    private let d = UserDefaults.standard

    private override init() {
        super.init()
        manager.delegate = self
        manager.desiredAccuracy = kCLLocationAccuracyKilometer
        if Demo.active {
            coordinate = CLLocationCoordinate2D(latitude: Demo.location.latitude, longitude: Demo.location.longitude)
            city = Demo.location.name
            return
        }
        if d.object(forKey: "lastLat") != nil {
            coordinate = CLLocationCoordinate2D(latitude: d.double(forKey: "lastLat"), longitude: d.double(forKey: "lastLon"))
            city = d.string(forKey: "lastCity")
        }
    }

    func start(force: Bool = false) {
        guard !Demo.active else { return }
        if !force, let last = lastUpdate, Date().timeIntervalSince(last) < 30 * 60 { return }
        refreshPermission()
        switch manager.authorizationStatus {
        case .notDetermined:
            status = "Waiting for location permission…"
            manager.requestWhenInUseAuthorization()
        case .authorized, .authorizedAlways:
            status = "Finding your location…"
            manager.requestLocation()
        default:
            status = coordinate == nil
                ? "Location access is off. Turn it on in System Settings, or choose a city."
                : "Location access is off, so times use your last known place."
        }
    }

    func refreshPermission() {
        let s = manager.authorizationStatus
        let off = s == .denied || s == .restricted || !CLLocationManager.locationServicesEnabled()
        if denied != off { denied = off }
    }

    func locationManagerDidChangeAuthorization(_ manager: CLLocationManager) {
        switch manager.authorizationStatus {
        case .authorized, .authorizedAlways: start(force: true)
        case .denied, .restricted: start(force: true)
        case .notDetermined: refreshPermission()
        default: break
        }
    }

    func locationManager(_ manager: CLLocationManager, didUpdateLocations locations: [CLLocation]) {
        guard let loc = locations.last else { return }
        lastUpdate = Date()
        coordinate = loc.coordinate
        status = ""
        d.set(loc.coordinate.latitude, forKey: "lastLat")
        d.set(loc.coordinate.longitude, forKey: "lastLon")
        CLGeocoder().reverseGeocodeLocation(loc, preferredLocale: Lang.locale) { [weak self] marks, _ in
            guard let self, let m = marks?.first else { return }
            let name = [m.locality, m.country].compactMap { $0 }.joined(separator: Lang.isArabic ? "، " : ", ")
            DispatchQueue.main.async {
                self.city = name.isEmpty ? nil : name
                self.d.set(self.city, forKey: "lastCity")
            }
        }
    }

    func locationManager(_ manager: CLLocationManager, didFailWithError error: Error) {
        status = coordinate == nil ? "Could not find your location. You can choose a city in Settings." : ""
    }
}

enum CLGeocoderHelper {
    static func find(_ query: String, completion: @escaping (Result<ResolvedLocation, Error>) -> Void) {
        CLGeocoder().geocodeAddressString(query, in: nil, preferredLocale: Lang.locale) { marks, error in
            DispatchQueue.main.async {
                guard let m = marks?.first, let loc = m.location else {
                    completion(.failure(error ?? NSError(domain: "NotchHub", code: 1)))
                    return
                }
                let name = [m.locality ?? m.name, m.country].compactMap { $0 }.joined(separator: Lang.isArabic ? "، " : ", ")
                completion(.success(ResolvedLocation(latitude: loc.coordinate.latitude,
                                                     longitude: loc.coordinate.longitude, name: name)))
            }
        }
    }
}
