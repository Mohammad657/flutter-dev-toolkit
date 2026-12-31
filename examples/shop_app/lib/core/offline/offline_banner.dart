import 'package:material_ui/material_ui.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/offline/outbox.dart';

/// Tells the user, above every page, that data can be old or that changes are
/// not sent yet.
class OfflineBanner extends StatelessWidget {
  const OfflineBanner({required this.outbox, required this.child, super.key});

  final Outbox outbox;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Expanded(child: child),
        ListenableBuilder(
          listenable: outbox,
          builder: (context, _) {
            final waiting = outbox.waiting.length;
            final refused = outbox.refused;
            if (!outbox.offline && waiting == 0 && refused.isEmpty) {
              return const SizedBox.shrink();
            }
            final colors = Theme.of(context).colorScheme;
            return Material(
              color: colors.secondaryContainer,
              child: SafeArea(
                top: false,
                child: Padding(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 16,
                    vertical: 8,
                  ),
                  child: Row(
                    children: [
                      Expanded(
                        child: Text(
                          [
                            if (outbox.offline) AppStrings.offlineNow,
                            if (waiting > 0)
                              '${AppStrings.changesWaiting} $waiting',
                            if (refused.isNotEmpty)
                              '${AppStrings.changeRefused} '
                                  '${refused.first.error}',
                          ].join('\n'),
                          style: TextStyle(color: colors.onSecondaryContainer),
                        ),
                      ),
                      if (refused.isNotEmpty)
                        TextButton(
                          onPressed: () => outbox.discard(refused.first),
                          child: const Text(AppStrings.discard),
                        )
                      else if (waiting > 0)
                        TextButton(
                          onPressed: outbox.sync,
                          child: const Text(AppStrings.sendNow),
                        ),
                    ],
                  ),
                ),
              ),
            );
          },
        ),
      ],
    );
  }
}
