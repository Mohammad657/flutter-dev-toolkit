import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/products/domain/entities/product_category.dart';

class ProductCategoryModel extends ProductCategory {
  const ProductCategoryModel({super.id, super.name});

  factory ProductCategoryModel.fromJson(Map<String, dynamic> json) =>
      ProductCategoryModel(
        id: readInt(json['id']),
        name: readString(json['name']),
      );
}
