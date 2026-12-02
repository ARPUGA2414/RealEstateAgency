# RealEstateAgency (ЛР №4, варіант 25)

Трирівнева архітектура: Controllers -> Services -> Repositories (MongoDB).
DI, AutoMapper, JWT (access + refresh), ролі User / Admin.

## Запуск (MongoDB Atlas)
1. В Atlas: Security -> Network Access -> додайте свою IP-адресу (або 0.0.0.0/0 для навчання).
2. Задайте пароль користувача БД через User Secrets (у файл він не потрапляє):
       cd RealEstateAgency
       dotnet user-secrets set "MongoDb:Password" "<пароль>"
   У Visual Studio: ПКМ на проєкті -> Manage User Secrets -> додати {"MongoDb": {"Password": "<пароль>"}}.
3. Виконайте `dotnet run` (або F5). У консолі має з'явитися
   "Підключення до MongoDB Atlas успішне".
4. Swagger відкривається на головній сторінці (http://localhost:5100/).

Адміністратор створюється автоматично: admin / Admin123! (див. appsettings.json).
Колекції (realtors, listings, deals, users) створюються автоматично в базі RealEstateAgencyDb.
