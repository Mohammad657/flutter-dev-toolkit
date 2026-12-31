import 'package:material_ui/material_ui.dart';
import 'package:shop_app/core/constants/app_strings.dart';

/// The only page that was written by hand: the way to the generated ones.
class HomePage extends StatelessWidget {
  const HomePage({required this.onSignOut, required this.onOpen, super.key});

  final VoidCallback onSignOut;
  final void Function(HomeEntry entry) onOpen;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text(AppStrings.appName),
        actions: [
          IconButton(
            onPressed: onSignOut,
            tooltip: AppStrings.signOut,
            icon: const Icon(Icons.logout),
          ),
        ],
      ),
      body: ListView(
        children: [
          for (final entry in HomeEntry.values)
            ListTile(
              leading: Icon(entry.icon),
              title: Text(entry.title),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => onOpen(entry),
            ),
        ],
      ),
    );
  }
}

enum HomeEntry {
  products(AppStrings.getProductsTitle, Icons.inventory_2_outlined),
  orders(AppStrings.getOrdersTitle, Icons.receipt_long_outlined),
  newOrders(AppStrings.watchOrderEventsTitle, Icons.bolt_outlined),
  chat(AppStrings.watchChatTitle, Icons.chat_outlined);

  const HomeEntry(this.title, this.icon);

  final String title;
  final IconData icon;
}
