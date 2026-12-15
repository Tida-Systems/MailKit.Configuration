# Changelog

## [5.1.0]

### Fixed

- `MailTidaFactory.CreateMessage()` now uses the account username as the sender address when no alias is configured and the username can be parsed as a mailbox address with a domain.
- An explicitly configured alias continues to take precedence. If neither an alias nor a suitable username is available, the sender remains unset for the caller to supply.

The public API, configuration schema, and authentication behavior remain unchanged.

### Dependencies

- Updated MailKit from 5.0.0 to 5.1.0.
- 
## [5.0.0]

### Added

- Initial public release with SMTP, POP3, and IMAP client factories, named accounts with inherited configuration, automatic configuration reload, and Native AOT support.
