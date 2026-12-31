// Tolerant readers: a number sent as text, or a missing field, does not crash
// the app.

Object? readPath(Object? json, List<String> path) {
  var current = json;
  for (final key in path) {
    if (current is! Map) return null;
    current = current[key];
  }
  return current;
}

String? readString(Object? value) => switch (value) {
  null || Map() || List() => null,
  _ => value.toString(),
};

int? readInt(Object? value) => switch (value) {
  final num n => n.toInt(),
  final String s => int.tryParse(s),
  _ => null,
};

double? readDouble(Object? value) => switch (value) {
  final num n => n.toDouble(),
  final String s => double.tryParse(s),
  _ => null,
};

bool? readBool(Object? value) => switch (value) {
  final bool b => b,
  1 || '1' || 'true' => true,
  0 || '0' || 'false' => false,
  _ => null,
};

Map<String, dynamic>? readMap(Object? value) =>
    value is Map<String, dynamic> ? value : null;

List<dynamic>? readList(Object? value) => value is List<dynamic> ? value : null;

DateTime? readDateTime(Object? value) =>
    value is String ? DateTime.tryParse(value) : null;

T? readObject<T>(
  Object? value,
  T Function(Map<String, dynamic> json) fromJson,
) => value is Map<String, dynamic> ? fromJson(value) : null;

List<T> readObjects<T>(
  Object? value,
  T Function(Map<String, dynamic> json) fromJson,
) => [
  if (value is List<dynamic>)
    for (final item in value.whereType<Map<String, dynamic>>()) fromJson(item),
];

List<T> readValues<T>(Object? value, T? Function(Object? value) read) => [
  if (value is List<dynamic>)
    for (final Object? item in value) ?read(item),
];
