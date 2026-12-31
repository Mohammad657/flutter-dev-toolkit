import 'package:hive_ce_flutter/hive_flutter.dart';

/// Texts that stay on the device. They are not encrypted, so tokens and
/// passwords belong in the secure store.
abstract interface class LocalStore {
  Future<String?> read(String key);
  Future<Map<String, String>> readAll();
  Future<void> write(String key, String value);
  Future<void> delete(String key);
  Future<void> clear();
}

class HiveStore implements LocalStore {
  HiveStore(this.name);

  final String name;
  static Future<void>? _ready;
  Future<Box<String>>? _opened;

  Future<Box<String>> get _box => _opened ??= _open();

  Future<Box<String>> _open() async {
    await (_ready ??= Hive.initFlutter());
    return Hive.openBox<String>(name);
  }

  @override
  Future<String?> read(String key) async => (await _box).get(key);

  @override
  Future<Map<String, String>> readAll() async => {
    for (final MapEntry(:key, :value) in (await _box).toMap().entries)
      '$key': value,
  };

  @override
  Future<void> write(String key, String value) async =>
      (await _box).put(key, value);

  @override
  Future<void> delete(String key) async => (await _box).delete(key);

  @override
  Future<void> clear() async => (await _box).clear();
}
