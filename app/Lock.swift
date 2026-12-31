import CryptoKit
import Foundation
import Security

enum Lock {
  static let acct = "slips-" + (Bundle.main.infoDictionary?["CFBundleVersion"] as? String ?? "0"),
    Q: [String: Any] = [
      kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: Bundle.main.bundleIdentifier ?? "Sill",
      kSecAttrAccount as String: acct,
    ]
  static var held: SymmetricKey?
  static func key(_ make: Bool) -> SymmetricKey? {
    if let k = held { return k }
    SecKeychainSetUserInteractionAllowed(false)
    defer { SecKeychainSetUserInteractionAllowed(true) }
    var q = Q
    var r: AnyObject?
    q[kSecReturnData as String] = true
    if SecItemCopyMatching(q as CFDictionary, &r) == errSecSuccess, let d = r as? Data, d.count == 32 {
      held = SymmetricKey(data: d)
      return held
    }
    guard make else { return nil }
    SecItemDelete(Q as CFDictionary)
    let k = SymmetricKey(size: .bits256)
    var a = Q
    a[kSecValueData as String] = k.withUnsafeBytes { Data($0) }
    guard SecItemAdd(a as CFDictionary, nil) == errSecSuccess else { return nil }
    held = k
    return k
  }
  static func shut(_ d: Data) -> Data? { key(true).flatMap { try? AES.GCM.seal(d, using: $0).combined } }
  static func open(_ d: Data) -> Data? {
    guard let k = key(false), let b = try? AES.GCM.SealedBox(combined: d) else { return nil }
    return try? AES.GCM.open(b, using: k)
  }
}
