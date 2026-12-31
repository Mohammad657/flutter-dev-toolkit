import 'package:shop_app/core/constants/app_strings.dart';

abstract final class Validators {
  static String? required(String? value) =>
      value == null || value.trim().isEmpty ? AppStrings.requiredField : null;

  static String? email(String? value) {
    final missing = required(value);
    if (missing != null) return missing;
    final valid = RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(value!.trim());
    return valid ? null : AppStrings.invalidEmail;
  }

  static String? integer(String? value) =>
      required(value) ??
      (int.tryParse(value!.trim()) == null ? AppStrings.invalidNumber : null);

  static String? decimal(String? value) =>
      required(value) ??
      (double.tryParse(value!.trim()) == null
          ? AppStrings.invalidNumber
          : null);

  static String? match(String? value, String other) =>
      required(value) ??
      (value == other ? null : AppStrings.passwordsDoNotMatch);
}
