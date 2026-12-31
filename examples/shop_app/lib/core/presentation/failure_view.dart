import 'package:material_ui/material_ui.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/error/failure.dart';

/// The text of the server, or a general one.
String failureText(Failure failure) =>
    failure.message ??
    switch (failure) {
      NetworkFailure() => AppStrings.networkError,
      KeptOffline() => AppStrings.keptOffline,
      UnauthorizedFailure() || ServerFailure() => AppStrings.unknownError,
    };

class FailureView extends StatelessWidget {
  const FailureView({required this.failure, required this.onRetry, super.key});

  final Failure failure;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(failureText(failure), textAlign: TextAlign.center),
            const SizedBox(height: 16),
            FilledButton(
              onPressed: onRetry,
              child: const Text(AppStrings.retry),
            ),
          ],
        ),
      ),
    );
  }
}
