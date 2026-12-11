# Changelog

All notable changes to ShardSafe will be documented in this file.

## [Unreleased] - 2024-10-28

### Removed
- **Robocopy integration**: Removed Robocopy support entirely, using only .NET copy engine
  - Simplified codebase by removing RobocopyAdapter, Robocopy detection logic
  - .NET engine provides better filtering, junction detection, and safety features
  - No external dependencies required - pure C# implementation
  - Removed bundled Robocopy.exe and Resources folder
  - Removed Robocopy-specific documentation

### Added
- Comprehensive documentation suite in `docs/` directory
  - Architecture guide with system diagrams
  - Detailed configuration reference
  - Complete filtering system documentation
  - Troubleshooting guide
  - Quick start guide
- Junction point detection and automatic skipping
  - Prevents "access denied" errors for Documents, My Pictures, My Videos
  - Applies during both enumeration and copy phases
- AppData directory exclusion
  - Automatically skips all `%APPDATA%` directories
  - Includes Local, Roaming, and LocalLow AppData
- Enhanced file filtering
  - Integration with copy engine for real-time filtering
  - Hidden file/directory detection
  - Per-path filter support
- Max file size filtering
  - Configurable via `MaxFileSizeMB` setting
  - Skip files larger than specified size
- Extended file type exclusions
  - Added 20+ additional file types to default exclusions
  - Build artifacts (`.obj`, `.pdb`, `.pyc`, etc.)
  - IDE files (`.suo`, `.user`, `.sdf`, etc.)
  - Cache files (`.cache`, `.swp`, `.crdownload`)
  - Lock files (`.lock`, `.lck`)
  - Browser extensions (`.crx`)
- Backup destination notification
  - Displays destination at start of backup
  - Shows source paths being backed up

### Fixed
- Configuration validation now provides helpful error messages
- Automatic configuration file creation with sensible defaults
- Dependency injection for nested configuration objects
- Hidden files now properly excluded during copy phase
- Junction points no longer cause access denied errors
- AppData directories no longer attempted to be backed up

### Changed
- Default configuration includes user profile as source path
- Improved error handling for access denied scenarios
- Better logging of exclusion decisions
- ConfigLoader now creates config file if missing

### Security
- Application never deletes source files (design guarantee)
- Junction point traversal protection
- Read-only operations on source files
- Path validation ensures absolute paths only

## Known Issues / Future Work

### Planned Features
- [ ] Parallel copy workers with dynamic scaling
- [ ] Real-time progress display (file X of Y, Z% complete)
- [ ] Dry-run/preview mode
- [ ] Hash verification output in debug mode
- [ ] Destination path confirmation prompt
- [ ] Unit tests for safety guarantees

### Performance
- Current implementation is single-threaded
- Large directory enumeration can be slow
- No parallel file copying yet

## Version History

### 1.0.0 (Current)
- Initial release
- Core backup functionality
- Filtering system
- Junction point detection
- AppData exclusion
- Extended file type exclusions

