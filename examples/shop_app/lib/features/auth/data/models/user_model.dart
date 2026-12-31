import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/auth/domain/entities/user.dart';

class UserModel extends User {
  const UserModel({super.id, super.name, super.email});

  factory UserModel.fromJson(Map<String, dynamic> json) => UserModel(
    id: readInt(json['id']),
    name: readString(json['name']),
    email: readString(json['email']),
  );

  Map<String, dynamic> toJson() => {'id': id, 'name': name, 'email': email};
}
