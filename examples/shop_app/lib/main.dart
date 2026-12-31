import 'package:material_ui/material_ui.dart';
import 'package:shop_app/app/app.dart';
import 'package:shop_app/app/injection.dart';
import 'package:shop_app/core/session/session_manager.dart';

void main() {
  WidgetsFlutterBinding.ensureInitialized();
  configureDependencies();
  // The splash screen stays visible until the saved session is read.
  getIt<SessionManager>().restore();
  runApp(const App());
}
