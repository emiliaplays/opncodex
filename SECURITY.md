# Security policy

OpnCodex is a preview release. Use trusted projects and review every action that can change files, operate a window or send data outside your computer.

## Report a vulnerability

Please contact the project maintainer, [emiliaplays](https://github.com/emiliaplays), privately. If the repository's **Security** tab offers **Report a vulnerability**, use that option. Otherwise, request a private contact channel without posting exploit details or personal data in a public issue.

Include the app version, Windows version, affected feature, expected behavior, observed impact and steps to reproduce with synthetic data. Never include real tokens, account details, screenshots of private windows or confidential files.

## Local execution and permissions

- Built-in file tools check project paths. PowerShell, the terminal, Git hooks, MCP servers and OpenCode run with your Windows account permissions. Approved programs can access files outside the project and use the network.
- The client uses a separate inference process and a user-scoped named pipe for each model request. The desktop client handles tool approvals. Process separation alone does not isolate a command from your system.
- Git worktrees separate file changes. Only a separately launched Windows Sandbox provides a guest environment. The generated sandbox folder contains copies of selected files. Use trusted directories and review those copies.
- Review each MCP program's full executable path and arguments. Enabling multiple servers lets the model request tools from those servers.
- Background tasks after exit are off by default. When enabled, the worker processes scheduled drafts and text requests without project tools. It stops when the app reopens.

## Computer Use and browser access

Keep the connected window visible. Check the preview and focused field before each action. Window checks cannot detect every change between approval and input. Disconnect before entering passwords, using passkeys or handling sensitive data.

Masking the top of a screenshot can hide part of a window. Window titles and accessible control names may still reveal private information. Keyboard input follows the focused control. The `window_fill` tool also checks the selected field's identity.

External navigation in the embedded browser is disabled by default. The navigation filter does not provide firewall protection. Use your regular browser for sensitive sign-ins. Keep secrets out of the application directory.

## Stored data and sharing

- Profiles share one Windows account. Treat the unencrypted SQLite database, local logs, exports and edit backups as private. Temporary chat suppresses the app's internal conversation history. Other programs may still record activity or create files.
- Anyone on the same PC who knows a snapshot URL can read it while active. Revoke links under **Data controls**. Revocation cannot recall copies already saved.
- Device cards contain public keys. Compare fingerprints on both devices through an independent trusted channel before pairing. The app creates a P-256 key for each profile on first use and protects the private key with Windows data protection for the current account. Transfer files use a derived key and AES-GCM. This feature has not had an independent security audit. Losing access to a profile or Windows account can make saved transfers unreadable.
- Remote prompts and code reviews are optional. Inspect the text before confirming. The selected server may retain or process the submitted data. For confidential work, use local inference and leave external services, dictation and third-party integrations disabled.

## Verify a release

The preview has no automatic updater or code signature. Download the Windows archive from [GitHub Releases](https://github.com/emiliaplays/opncodex/releases) and compare its SHA-256 hash with the checksum file for the same version. The [installation guide](README.md#installation) includes the PowerShell command. A matching checksum confirms that the file matches the published bytes. It does not authenticate the publisher.
