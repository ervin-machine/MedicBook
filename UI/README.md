# Flutter aplikacije

Ovaj folder drzi obje Flutter aplikacije. Kreiraju se jednom, iz ovog foldera:

```bash
flutter create --org ba.medibook --platforms=windows medibook_desktop
flutter create --org ba.medibook --platforms=android medibook_mobile
```

Adrese API-ja (po uputama za predaju, samo HTTP):

| Aplikacija | Base URL |
| --- | --- |
| medibook_desktop (Windows) | http://localhost:5000/api |
| medibook_mobile (Android emulator) | http://10.0.2.2:5000/api |
