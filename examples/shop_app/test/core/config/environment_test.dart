import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/config/environment.dart';

void main() {
  test('every environment has its own backend', () {
    final urls = {for (final e in Environment.values) e.baseUrl};
    expect(urls, hasLength(Environment.values.length));
    expect(urls, everyElement(endsWith('/')));
  });

  test('only a release uses the real backend by itself', () {
    expect(Environment.choose('', release: true), Environment.prod);
    expect(Environment.choose('', release: false), isNot(Environment.prod));
    expect(Environment.choose('prod', release: false), Environment.prod);
  });

  test('a wrong name is an error, not another backend', () {
    expect(
      () => Environment.choose('live', release: true),
      throwsArgumentError,
    );
  });
}
