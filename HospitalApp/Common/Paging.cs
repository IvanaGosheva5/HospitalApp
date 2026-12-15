namespace HospitalApp.Common;

public static class Paging
{
    public static (int Page, int TotalPages) Calculate(int requestedPage, int totalItems, int pageSize)
    {
        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Размерът на страницата трябва да е поне 1.");
        }

        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        var page = Math.Clamp(requestedPage, 1, totalPages);

        return (page, totalPages);
    }
}