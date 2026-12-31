import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/products/domain/entities/photo.dart';

class PhotoModel extends Photo {
  const PhotoModel({super.url});

  factory PhotoModel.fromJson(Map<String, dynamic> json) =>
      PhotoModel(url: readString(json['url']));
}
