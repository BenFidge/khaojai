import UIKit
import UniformTypeIdentifiers
import Vision
import ImageIO

final class ShareController: UIViewController {
    private let status = UILabel()
    private let draft = UITextView()
    private var loading: Progress?
    private var closed = false

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = .systemBackground
        status.numberOfLines = 0
        status.font = .preferredFont(forTextStyle: .body)
        status.adjustsFontForContentSizeCategory = true
        status.text = "Review one shared item locally. Copy only text you can share with other apps."
        draft.accessibilityLabel = "Check or type Thai"
        draft.font = .preferredFont(forTextStyle: .title3)
        draft.adjustsFontForContentSizeCategory = true
        draft.autocorrectionType = .no
        let stack = UIStackView(arrangedSubviews: [status, draft])
        stack.axis = .vertical
        stack.spacing = 10
        for (title, action) in [("Copy for 60 seconds", #selector(copyDraft)), ("Discard", #selector(finish))] {
            let button = UIButton(type: .system)
            button.setTitle(title, for: .normal)
            button.heightAnchor.constraint(greaterThanOrEqualToConstant: 44).isActive = true
            button.addTarget(self, action: action, for: .touchUpInside)
            stack.addArrangedSubview(button)
        }
        view.addSubview(stack)
        stack.translatesAutoresizingMaskIntoConstraints = false
        let guide = view.safeAreaLayoutGuide
        NSLayoutConstraint.activate([
            stack.leadingAnchor.constraint(equalTo: guide.leadingAnchor, constant: 18),
            stack.trailingAnchor.constraint(equalTo: guide.trailingAnchor, constant: -18),
            stack.topAnchor.constraint(equalTo: guide.topAnchor, constant: 16),
            stack.bottomAnchor.constraint(equalTo: view.keyboardLayoutGuide.topAnchor, constant: -12)
        ])
        let items = extensionContext?.inputItems as? [NSExtensionItem] ?? []
        guard items.count == 1 else { status.text = "Share one item at a time."; return }
        let attachments = items[0].attachments ?? []
        if attachments.isEmpty {
            receive(items[0].attributedContentText?.string)
            return
        }
        guard attachments.count == 1 else { status.text = "Share one item at a time."; return }
        let source = attachments[0]
        if source.canLoadObject(ofClass: NSString.self) {
            loading = source.loadObject(ofClass: NSString.self) { [weak self] value, _ in
                DispatchQueue.main.async { self?.receive(value as? String) }
            }
        } else if source.hasItemConformingToTypeIdentifier(UTType.image.identifier) {
            status.text = "Looking for Thai on this device…"
            loading = source.loadFileRepresentation(forTypeIdentifier: UTType.image.identifier) { [weak self] url, _ in
                let result = url.flatMap { Self.read($0) }
                DispatchQueue.main.async { self?.receive(result) }
            }
        } else { receive(nil) }
    }

    nonisolated private static func read(_ url: URL) -> String? {
        let request = VNRecognizeTextRequest()
        request.recognitionLevel = .accurate
        guard let languages = try? request.supportedRecognitionLanguages(),
              let thai = languages.first(where: { $0.hasPrefix("th-") }),
              let source = CGImageSourceCreateWithURL(url as CFURL, nil),
              let image = CGImageSourceCreateThumbnailAtIndex(source, 0, [
                kCGImageSourceCreateThumbnailFromImageAlways: true,
                kCGImageSourceCreateThumbnailWithTransform: true,
                kCGImageSourceThumbnailMaxPixelSize: 1400
              ] as CFDictionary) else { return nil }
        request.recognitionLanguages = [thai]
        do { try VNImageRequestHandler(cgImage: image).perform([request]) }
        catch { return nil }
        return request.results?.compactMap { $0.topCandidates(1).first?.string }
            .filter { $0.range(of: "[ก-๛]", options: .regularExpression) != nil }.joined(separator: "\n")
    }

    private func receive(_ text: String?) {
        guard !closed, draft.text.isEmpty else { return }
        guard let text, !text.isEmpty, text.utf16.count <= 2000 else {
            status.text = "No supported result. Type manually or share a smaller selection."
            return
        }
        draft.text = text
        status.text = "Check the text. Copy makes it available to other apps on this device. Paste into Everyday Thai → Printed Thai."
    }

    @objc private func copyDraft() {
        guard !draft.text.isEmpty, draft.text.utf16.count <= 2000 else {
            status.text = "Choose a shorter passage, up to 2,000 characters."
            return
        }
        UIPasteboard.general.setItems([[UTType.utf8PlainText.identifier: draft.text as String]],
            options: [.localOnly: true, .expirationDate: Date().addingTimeInterval(60)])
        finish()
    }

    @objc private func finish() {
        closed = true
        loading?.cancel()
        draft.text = ""
        extensionContext?.completeRequest(returningItems: nil)
    }
}
