import 'package:material_ui/material_ui.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/error/failure.dart';

void showMessage(BuildContext context, String text) {
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(text)));
}

void showFailure(BuildContext context, Failure failure) {
  final text =
      failure.message ??
      switch (failure) {
        NetworkFailure() => AppStrings.networkError,
        KeptOffline() => AppStrings.keptOffline,
        UnauthorizedFailure() => AppStrings.wrongCredentials,
        ServerFailure() => AppStrings.unknownError,
      };
  showMessage(context, text);
}
