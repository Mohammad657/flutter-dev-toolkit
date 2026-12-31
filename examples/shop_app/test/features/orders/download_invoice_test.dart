import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/orders/data/datasources/orders_remote_data_source.dart';
import 'package:shop_app/features/orders/data/repositories/orders_repository_impl.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';

import '../../helpers/fake_adapter.dart';

void main() {
  OrdersRepositoryImpl repository(FakeAdapter adapter) => OrdersRepositoryImpl(
    OrdersRemoteDataSource(
      Dio(BaseOptions(baseUrl: 'https://example.com/'))
        ..httpClientAdapter = adapter,
    ),
  );
  late Directory folder;
  setUp(() async => folder = await Directory.systemTemp.createTemp('app'));
  tearDown(() => folder.delete(recursive: true));

  test(
    'downloadInvoice saves the file and never writes over another one',
    () async {
      final adapter = FakeAdapter(200, {'a': 1});

      final first = await repository(adapter).downloadInvoice(
        const DownloadInvoiceParams(id: '1'),
        folder: folder.path,
      );
      final second = await repository(adapter).downloadInvoice(
        const DownloadInvoiceParams(id: '1'),
        folder: folder.path,
      );

      expect(adapter.sent.method, 'GET');
      expect(adapter.sent.path, 'orders/1/invoice');
      final paths = [
        for (final x in [first, second]) (x as Ok<String>).value,
      ];
      expect(paths.toSet(), hasLength(2));
      expect(File(paths.first).readAsStringSync(), '{"a":1}');
    },
  );

  test('downloadInvoice gives a failure and leaves no file', () async {
    final adapter = FakeAdapter(404, {'message': 'not there'});

    final result = await repository(adapter).downloadInvoice(
      const DownloadInvoiceParams(id: '1'),
      folder: folder.path,
    );

    expect(result, isA<Err<String>>());
    expect(folder.listSync(), isEmpty);
  });
}
