import 'package:material_ui/material_ui.dart';
import 'package:shop_app/app/injection.dart';
import 'package:shop_app/app/router.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/offline/offline_banner.dart';

class App extends StatefulWidget {
  const App({super.key});

  @override
  State<App> createState() => _AppState();
}

class _AppState extends State<App> {
  final _router = createRouter(getIt());

  @override
  void dispose() {
    _router.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return MaterialApp.router(
      title: AppStrings.appName,
      debugShowCheckedModeBanner: false,
      theme: ThemeData(colorSchemeSeed: Colors.indigo),
      darkTheme: ThemeData(
        colorSchemeSeed: Colors.indigo,
        brightness: Brightness.dark,
      ),
      routerConfig: _router,
      builder: (context, child) => OfflineBanner(
        outbox: getIt(),
        child: child ?? const SizedBox.shrink(),
      ),
    );
  }
}
