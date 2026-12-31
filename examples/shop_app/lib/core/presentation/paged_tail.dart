import 'package:material_ui/material_ui.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/paged_state.dart';

/// The last row of a list. It asks for the next page when it becomes visible.
class PagedTail extends StatelessWidget {
  const PagedTail({
    required this.state,
    required this.onMore,
    required this.onRetry,
    super.key,
  });

  final PagedState<Object?> state;
  final VoidCallback onMore;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final failure = state.failure;
    if (failure != null) return FailureView(failure: failure, onRetry: onRetry);
    if (state.done) return const SizedBox(height: 80);
    if (!state.loading) {
      WidgetsBinding.instance.addPostFrameCallback((_) => onMore());
    }
    return const Padding(
      padding: EdgeInsets.all(24),
      child: Center(child: CircularProgressIndicator()),
    );
  }
}
