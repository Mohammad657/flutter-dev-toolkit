<div dir="rtl">

# تشخيص مشروع

مشروع من زميل، أو مشروعك بعد سنة، لا يُبنى. اعرف أي الإصدارات لا تتوافق، وأصلح أصغر شيء.

| | |
|---|---|
| **الهدف** | السبب، ومشروع يُبنى |
| **تحتاج** | [الأدوات](../installation.md) ومشروع Flutter فيه Android |
| **الصعوبة** | سهل |

## 1. افحصه

```powershell
projectdoctor old_app --problems
```

```text
old_app   C:\apps\old_app

❌ Gradle  9.4.0   [Incompatible]
     Needed: 9.5.0+
     Android Gradle Plugin 9.3.1 needs Gradle 9.5.0 or newer.
     Flutter will soon drop support for versions older than 9.5.0.
     Place: android/gradle/wrapper/gradle-wrapper.properties:1
     Fix: Update it to 9.5.0 or newer.
       > gradlew wrapper --gradle-version 9.5.0
     Source: https://developer.android.com/build/releases/about-agp

Incompatible: 1   Compatible: 11
This only compares versions. It does not promise that the build works.
```

لم يتغير شيء. رمز الخروج `3` لأن شيئًا غير متوافق.

اقرأ من الأعلى: ما الخطأ، ولماذا، وأين كُتب، وأي صفحة رسمية تقول ذلك.

## 2. قرّر أين تصلحه

| اختر | متى |
|---|---|
| `fix --environment` | يجب أن يبقى المشروع كما هو، مثلًا لأن غيرك يبنيه بأدوات أقدم |
| `fix` | يجب أن ينتقل المشروع إلى إصدارات أحدث |

هنا لا يتوافق ملفان في المشروع نفسه. لا تحل ذلك أي أداة أخرى على الجهاز، لذلك يجب أن يتغير المشروع.

## 3. شاهد التغيير

```powershell
projectdoctor fix old_app
```

```text
android/gradle/wrapper/gradle-wrapper.properties
  - 1: distributionUrl=https\://services.gradle.org/distributions/gradle-9.4.0-all.zip
  + 1: distributionUrl=https\://services.gradle.org/distributions/gradle-9.5.0-all.zip

Apply these changes? Type "yes":
```

اكتب `yes`. تُحفظ نسخة من الملف خارج المشروع، ويعمل الفحص من جديد.

## 4. ابنِ

```powershell
cd old_app
flutter build apk --debug
```

في النافذة تجد الشيء نفسه في **تجربة البناء**.

## تحقق من النتيجة

```powershell
projectdoctor old_app --problems
```

لا تُعرض أي مشكلة، ورمز الخروج `0`. للرجوع:

```powershell
projectdoctor undo old_app
```

## مشروع يحتاج Flutter أقدم

إذا احتاج المشروع أدوات أقدم فأعطه أدواته:

```powershell
projectdoctor fix old_app --environment
projectdoctor run old_app -- flutter build apk --debug
```

تبحث الأداة عن Flutter وJDK يقبلان المشروع، وتنزّل الناقص بعد موافقتك. لا تلاحظ المشاريع الأخرى ذلك.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| ❔ تعذّر التحقق | القيمة محسوبة في ملف Gradle، أو أحدث من الجداول. انظر إلى المكان المذكور |
| لا يوجد تغيير يمكن تطبيقه | الإصدار غير مكتوب كنص بسيط. تقول المخرجات ما تغيّره بيدك |
| ما زال البناء يفشل | الإصدارات سبب واحد فقط. انظر إلى أول خطأ من Gradle وإلى الإضافات |
| يستخدم المحرر الأدوات القديمة | شغّله من طرفية المشروع، أو ابنِ بـ `projectdoctor run` |

## صفحات ذات صلة

- [Project Doctor](../project-doctor.md)
- [أي JDK؟](../android-sdk-manager.md#which-jdk)

</div>
