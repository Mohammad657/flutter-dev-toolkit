import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/data/datasources/products_remote_data_source.dart';
import 'package:shop_app/features/products/data/repositories/products_repository_impl.dart';
import 'package:shop_app/features/products/domain/entities/photo.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';
import 'package:shop_app/core/files/app_file.dart';

import '../../helpers/fake_adapter.dart';

void main() {
  ProductsRepositoryImpl repository(FakeAdapter adapter) =>
      ProductsRepositoryImpl(
        ProductsRemoteDataSource(
          Dio(BaseOptions(baseUrl: 'https://example.com/'))
            ..httpClientAdapter = adapter,
        ),
      );

  test('createPhoto sends the request and reads the response', () async {
    final adapter = FakeAdapter(200, {'url': 'https://example.com/1'});

    final result = await repository(adapter).createPhoto(
      CreatePhotoParams(
        id: '1',
        photo: AppFile.bytes('a.txt', [1, 2, 3]),
        caption: 'caption',
      ),
    );

    final sent = adapter.sent;
    expect(sent.method, 'POST');
    expect(sent.path, 'products/1/photo');
    final value = (result as Ok<Photo>).value;
    expect(value.url, 'https://example.com/1');
  });

  test('createPhoto gives a failure with the server text', () async {
    final adapter = FakeAdapter(422, {'message': 'not allowed'});

    final result = await repository(adapter).createPhoto(
      CreatePhotoParams(
        id: '1',
        photo: AppFile.bytes('a.txt', [1, 2, 3]),
        caption: 'caption',
      ),
    );

    expect(
      result,
      isA<Err<Photo>>().having(
        (e) => e.failure,
        'failure',
        isA<ServerFailure>().having((f) => f.message, 'message', 'not allowed'),
      ),
    );
  });
}
