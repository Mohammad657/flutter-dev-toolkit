import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/features/orders/domain/entities/order_event.dart';
import 'package:shop_app/features/orders/presentation/cubit/watch_order_events_cubit.dart';

class WatchOrderEventsPage extends StatefulWidget {
  const WatchOrderEventsPage({super.key});

  @override
  State<WatchOrderEventsPage> createState() => _WatchOrderEventsPageState();
}

class _WatchOrderEventsPageState extends State<WatchOrderEventsPage> {
  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.watchOrderEventsTitle)),
      body: BlocBuilder<WatchOrderEventsCubit, LiveState<OrderEvent>>(
        builder: (context, state) {
          final failure = state.failure;
          return Column(
            children: [
              if (state.status != LiveStatus.open && failure == null)
                const LinearProgressIndicator(),
              if (failure != null)
                FailureView(
                  failure: failure,
                  onRetry: () => context.read<WatchOrderEventsCubit>().load(),
                ),
              Expanded(
                child: state.messages.isEmpty
                    ? const Center(child: Text(AppStrings.noData))
                    : ListView.builder(
                        reverse: true,
                        itemCount: state.messages.length,
                        itemBuilder: (context, index) {
                          final message = state.messages[index];
                          final item = message.data;
                          return ListTile(
                            title: Text(item.customer ?? ''),
                            subtitle: Text('${item.total ?? ''}'),
                            trailing: message.event == 'message'
                                ? null
                                : Text(message.event),
                          );
                        },
                      ),
              ),
            ],
          );
        },
      ),
    );
  }
}
