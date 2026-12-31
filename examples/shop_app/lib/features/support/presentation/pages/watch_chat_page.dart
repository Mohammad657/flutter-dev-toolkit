import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/core/presentation/failure_view.dart';

import 'package:shop_app/features/support/presentation/cubit/watch_chat_cubit.dart';

class WatchChatPage extends StatefulWidget {
  const WatchChatPage({super.key});

  @override
  State<WatchChatPage> createState() => _WatchChatPageState();
}

class _WatchChatPageState extends State<WatchChatPage> {
  final _text = TextEditingController();

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  void _send() {
    final text = _text.text.trim();
    if (text.isEmpty) return;
    // The text stays when there is no connection.
    if (context.read<WatchChatCubit>().send(text)) _text.clear();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.watchChatTitle)),
      body: BlocBuilder<WatchChatCubit, LiveState<Object>>(
        builder: (context, state) {
          final failure = state.failure;
          return Column(
            children: [
              if (state.status != LiveStatus.open && failure == null)
                const LinearProgressIndicator(),
              if (failure != null)
                FailureView(
                  failure: failure,
                  onRetry: () => context.read<WatchChatCubit>().load(),
                ),
              Expanded(
                child: state.messages.isEmpty
                    ? const Center(child: Text(AppStrings.noData))
                    : ListView.builder(
                        reverse: true,
                        itemCount: state.messages.length,
                        itemBuilder: (context, index) {
                          final message = state.messages[index];
                          return ListTile(
                            title: Text('${message.data}'),

                            trailing: message.event == 'message'
                                ? null
                                : Text(message.event),
                          );
                        },
                      ),
              ),
              SafeArea(
                top: false,
                child: Padding(
                  padding: const EdgeInsets.all(12),
                  child: Row(
                    children: [
                      Expanded(
                        child: TextField(
                          controller: _text,
                          onSubmitted: (_) => _send(),
                          decoration: const InputDecoration(
                            hintText: AppStrings.message,
                            border: OutlineInputBorder(),
                          ),
                        ),
                      ),
                      IconButton(
                        onPressed: _send,
                        tooltip: AppStrings.send,
                        icon: const Icon(Icons.send),
                      ),
                    ],
                  ),
                ),
              ),
            ],
          );
        },
      ),
    );
  }
}
