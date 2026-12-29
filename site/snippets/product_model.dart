import 'package:my_shop/core/utils/json_reader.dart';
import 'package:my_shop/features/products/domain/entities/product.dart';

class ProductModel extends Product {
  const ProductModel({super.id, super.title, super.price});

  factory ProductModel.fromJson(Map<String, dynamic> json) => ProductModel(
    id: readInt(json['id']),
    title: readString(json['title']),
    price: readDouble(json['price']),
  );
}
