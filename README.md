# Orders API — واجهة برمجية لإدارة الطلبات

<div dir="rtl">

مشروع تجريبي (Portfolio) بواجهة ASP.NET Core 8 مبنية بمعمارية نظيفة، وبيانات وهمية بالكامل. مفيش أي كود من شغل عميل أو شركة.

## بيعمل إيه

- إنشاء طلب والتحقق من صحته (اسم العميل، الأصناف، الكمية، السعر).
- استرجاع طلب واحد أو قائمة طلبات مع ترقيم صفحات.
- حماية كل نقاط النهاية بـ JWT، مع Swagger فيه زر Authorize جاهز للتجربة.
- الحساب المالي (إجمالي الطلب وإجمالي كل سطر) جوه الـ Domain، مش في قاعدة البيانات.

## المعمارية

```
Orders.Domain          الكيانات وقواعد العمل (Order, OrderItem) — مفيش أي اعتماديات
Orders.Application     حالات الاستخدام: CQRS بأوامر واستعلامات (MediatR) + التحقق (FluentValidation)
Orders.Infrastructure  EF Core + SQLite، تنفيذ IAppDbContext
Orders.Api             Minimal APIs + JWT + Swagger
Orders.Tests           اختبارات الوحدة والسلوك
```

قواعد العمل محصورة جوه الكيان: مستحيل تعمل طلب من غير أصناف، أو كمية صفر، أو سعر سالب، حتى لو الـ API اتفّ عليها.

## التشغيل

```bash
dotnet run --project src/Orders.Api
# http://localhost:5000/swagger
```

## تجربة سريعة

```bash
# 1) توكن (بيانات تجريبية، أي باسورد)
curl -X POST http://localhost:5000/auth/token \
  -H 'Content-Type: application/json' \
  -d '{"username":"demo","password":"demo"}'

# 2) إنشاء طلب
curl -X POST http://localhost:5000/api/orders \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"customerName":"Portfolio Demo","items":[
        {"productName":"Wireless Keyboard","unitPrice":25.5,"quantity":2},
        {"productName":"USB-C Hub","unitPrice":40,"quantity":1}]}'
```

الإنشاء بيرجّع معرّف الطلب بس (201 Created)، وده مخرج حقيقي من تشغيل فعلي:

```json
{"id":"ae4d918b-289f-4194-8940-fae22003059d"}
```

بعدها بتجيب الطلب كامل بالمعرّف ده:

```bash
curl http://localhost:5000/api/orders/ae4d918b-289f-4194-8940-fae22003059d \
  -H "Authorization: Bearer $TOKEN"
```

مخرج حقيقي من نفس التشغيل، والإجمالي محسوب جوه الـ Domain:

```json
{"id":"ae4d918b-289f-4194-8940-fae22003059d","customerName":"Portfolio Demo","status":"Pending",
 "createdAt":"2026-12-08T09:43:36.961+00:00","total":91.0,
 "items":[{"productName":"Wireless Keyboard","unitPrice":25.5,"quantity":2,"lineTotal":51.0},
          {"productName":"USB-C Hub","unitPrice":40,"quantity":1,"lineTotal":40}]}
```

طلب فاضي يرجّع 400 مع رسالة واضحة:

```json
{"errors":{"Items":["At least one item is required."]}}
```

## الاختبارات

```bash
dotnet test
```

13 اختبار: قواعد العمل، تحقق المدخلات، الحفظ والاسترجاع على قاعدة بيانات حقيقية (SQLite in-memory)، والترتيب والترقيم.

## ملاحظات

- قاعدة البيانات SQLite عشان المشروع يشتغل من غير أي إعداد. الـ `IAppDbContext` هو مكان الاستبدال بـ SQL Server في مشروع حقيقي.
- المفتاح السري للتوكن للتجربة فقط، في الحقيقة يتقرأ من secret store.
- مفيش أي بيانات أو كود من أي عميل.

</div>
