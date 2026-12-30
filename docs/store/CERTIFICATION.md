# Penartis certification notes

## Notes for reviewers

Penartis – Screen Pen is a Windows x64 WPF application. No account, purchase, network connection or administrator rights are needed to draw. Exit any other Penartis edition from the tray before launching. A per-session mutex prevents duplicate overlays and competing shortcuts. A second launch of the same edition can restore the toolbar.

**Restricted capability justification.** The sole restricted capability, `runFullTrust`, enables a self-contained, medium-integrity desktop process. Penartis uses topmost transparent HWNDs over other applications, Win32 mouse and pen input, a notification icon, system-wide shortcuts and GDI screen capture. It runs as the signed-in user. It does not inject hooks into other processes, request UIAccess or install a driver. WPF message hooks handle messages on its own windows. RegisterHotKey delivers registered combinations, some only in drawing mode.

1. Open a document. Press Alt + Shift + D and draw with the mouse. Hold a roughly circular stroke to recognize a shape. Select and move it with the lasso.
2. Use Presentation to try Spotlight and Ghost Mode. Return to Mouse Mode with Alt + Shift + M to interact through the overlay. Closing the toolbar can leave the tray process running.
3. Choose a screenshot command to capture a screen, all screens or a region. GDI reads visible pixels after the user command, before the save dialog. Visible notifications can appear. Export transparent ink separately or copy to the Windows clipboard. No background capture or upload.
4. Under Settings, change the accent and restart. The package keeps local settings and diagnostics in its own LocalState. Launch at sign-in is off initially. Opting in uses the Windows startup task `penartisStartup` and respects system restrictions.
5. Settings → About includes optional support. Selecting the button opens https://buymeacoffee.com/emrecan15 in the default browser. The app handles no cards or transactions. Contributions unlock nothing. Exit via the notification icon.

## Türkçe inceleme özeti

Penartis, oturum açmış kullanıcının yetkileriyle çalışan bir WPF ekran kalemidir. Hesap, ödeme veya yönetici izni gerektirmez. Tek kısıtlı yetenek olan `runFullTrust`, saydam üst pencereler, Windows kalem ve fare girdisi, bildirim simgesi, RegisterHotKey kısayolları ve GDI ekran yakalama için kullanılır. Başka işlemlere kod enjekte edilmez. Aynı oturumda tek örnek çalışır.

Alt + Shift + D ile çizin, Alt + Shift + M ile fare moduna dönün. Yakalama yalnızca kullanıcı komutuyla başlar. Bildirimler görüntüye girebilir. PNG kaydı ve panoya kopyalama yereldir. Ayarlar pakete özeldir. Windows başlangıç görevi varsayılan olarak kapalıdır. Ayarlar → Hakkında bölümünden gönüllü destek bağlantısı tarayıcıda açılır. Uygulama ödeme işlemez ve destek ek özellik sağlamaz. Çıkış için bildirim alanını kullanın.

## Owner review before submission

[Store policies 10.5–10.8](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies) apply. Disclose local access to personal information in screenshots and user files. Review exception paths, plaintext diagnostic data and applicable protection requirements. Supply the public privacy URL even though no telemetry or remote crash sender was found.

Policy 10.8.2 requires a qualifying payment mechanism for voluntary donations. Opening an external page alone does not establish compliance. Confirm with Microsoft and the provider that this specific checkout meets the payment, authentication, confirmation and disclosure rules. Check the live page for rewards, memberships or digital goods and review the effect on the listing and rating. The configured production package includes the button at the owner's request. If Microsoft requires a change, resolve it and regenerate the candidate before submission.

## IARC guidance / Yaş derecelendirmesi

Answer for the actual distributed app. The provided tools and sample materials have no built-in depictions of violence, sex, gambling, drugs or profanity. Users can create arbitrary private drawings. There is no in-app community, chat, public sharing feed, location sharing, advertising, simulated gambling, paid feature or in-app browser. Disclose the external GitHub and voluntary payment links wherever the questionnaire asks about internet access, transactions or external links. Check the current wording and provider content. The questionnaire determines the rating.

Yanıtları dağıtılan uygulamaya göre verin. Kullanıcının yerel çizimleri ile uygulamanın sunduğu içeriği ayırın. Uygulamada sohbet, herkese açık paylaşım akışı, konum paylaşımı, reklam veya ücretli özellik yoktur. İnternet erişimi, bağlantılar ve ödemelerle ilgili sorularda harici GitHub ve gönüllü destek sayfalarını dikkate alın. Derecelendirmeyi anket belirler.
