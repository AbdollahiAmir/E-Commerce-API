using Shop_API.DTOs.FileDTOs;
using Shop_API.DTOs.MediaDTOs;

namespace Shop_API.Logics.IServices.IFileServices
{
    public interface IFileService
    {
        Task<FileDto> UploadAsync(FileUploadRequestDto request, CancellationToken cancellationToken = default);

        Task<PagedResult<FileListDto>> GetPagedAsync(int page, int pageSize, string? search, string? extension, bool? unused, CancellationToken cancellationToken = default);

        Task<FileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        Task<FileDto> UpdateAsync(Guid id, UpdateFileDto dto, CancellationToken cancellationToken = default);

        Task<(Stream Stream, string FileName, string ContentType)?> OpenAsync(Guid id, CancellationToken cancellationToken = default);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

        FileSettingsDto GetSettings();

        Task<int> RecoverPendingDeletionsAsync(CancellationToken cancellationToken = default);

        Task<int> RecoverPendingUploadsAsync(CancellationToken cancellationToken = default);

        Task<int> CleanupUnusedAsync(TimeSpan olderThan, CancellationToken cancellationToken = default);

        Task<int> CleanupOrphansAsync(TimeSpan minAge, CancellationToken cancellationToken = default);
    }
}
