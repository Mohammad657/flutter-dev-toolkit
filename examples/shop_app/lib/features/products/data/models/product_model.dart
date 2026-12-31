import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/products/data/models/product_category_model.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';

class ProductModel extends Product {
  const ProductModel({
    super.id,
    super.category,
    super.tags,
    super.madeAt,
    super.title,
    super.price,
    super.inStock,
  });

  factory ProductModel.fromJson(Map<String, dynamic> json) => ProductModel(
    id: readInt(json['id']),
    category: readObject(json['category'], ProductCategoryModel.fromJson),
    tags: readValues(json['tags'], readString),
    madeAt: readDateTime(json['made_at']),
    title: readString(json['title']),
    price: readDouble(json['price']),
    inStock: readBool(json['in_stock']),
  );
}
