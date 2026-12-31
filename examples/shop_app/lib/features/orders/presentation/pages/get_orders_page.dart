import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/presentation/cubit/get_orders_cubit.dart';

class GetOrdersPage extends StatelessWidget {
  const GetOrdersPage({required this.onCreate, super.key});

  final Future<bool?> Function() onCreate;

  @override
  Widget build(BuildContext context) {
    Future<void> load() => context.read<GetOrdersCubit>().load();
    Future<void> reloadAfter(Future<bool?> page) async {
      if ((await page ?? false) && context.mounted) await load();
    }

    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.getOrdersTitle)),
      floatingActionButton: FloatingActionButton(
        onPressed: () => reloadAfter(onCreate()),
        tooltip: AppStrings.add,
        child: const Icon(Icons.add),
      ),
      body: BlocBuilder<GetOrdersCubit, RequestState<List<Order>>>(
        builder: (context, state) => switch (state) {
          RequestInitial() ||
          RequestLoading() => const Center(child: CircularProgressIndicator()),
          RequestFailure(:final failure) => FailureView(
            failure: failure,
            onRetry: load,
          ),
          RequestSuccess(:final data) => RefreshIndicator(
            onRefresh: load,
            child: data.isEmpty
                // Scrollable, so that pull to refresh works here too.
                ? ListView(
                    padding: const EdgeInsets.all(48),
                    children: const [Center(child: Text(AppStrings.noData))],
                  )
                : ListView.separated(
                    physics: const AlwaysScrollableScrollPhysics(),
                    itemCount: data.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final item = data[index];
                      return ListTile(
                        title: Text(item.customer ?? ''),
                        subtitle: Text('${item.total ?? ''}'),
                      );
                    },
                  ),
          ),
        },
      ),
    );
  }
}
