namespace CBS.Domain.Banking;

public sealed class CustomerKycDocument
{
    private CustomerKycDocument()
    {
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string DocumentType { get; private set; } = string.Empty;
    public string ReferenceCode { get; private set; } = string.Empty;
    public DateOnly? IssuedOn { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }
    public KycDocumentStatus Status { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewedBy { get; private set; }

    public static CustomerKycDocument Record(
        Guid customerId,
        string documentType,
        string referenceCode,
        DateOnly? issuedOn,
        DateOnly? expiresOn,
        DateTimeOffset recordedAt)
    {
        var normalizedType = documentType.Trim();
        var normalizedReference = referenceCode.Trim();
        if (normalizedType.Length is 0 or > 40 ||
            normalizedReference.Length is 0 or > 64 ||
            !normalizedReference.StartsWith("SYNTH-", StringComparison.OrdinalIgnoreCase) ||
            normalizedReference.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
        {
            throw new BankingRuleException("Document metadata must use a SYNTH- reference code; do not enter a real document number.");
        }

        if (issuedOn.HasValue && expiresOn.HasValue && expiresOn.Value < issuedOn.Value)
        {
            throw new BankingRuleException("Document expiry must be on or after its issue date.");
        }

        return new CustomerKycDocument
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            DocumentType = normalizedType,
            ReferenceCode = normalizedReference,
            IssuedOn = issuedOn,
            ExpiresOn = expiresOn,
            Status = KycDocumentStatus.Pending,
            RecordedAt = recordedAt
        };
    }

    public void Review(bool verified, string reviewerId, DateTimeOffset reviewedAt)
    {
        if (Status != KycDocumentStatus.Pending)
        {
            throw new BankingRuleException("Only pending KYC documents can be reviewed.");
        }

        if (string.IsNullOrWhiteSpace(reviewerId))
        {
            throw new BankingRuleException("A reviewer is required.");
        }

        if (verified && ExpiresOn.HasValue && ExpiresOn.Value < DateOnly.FromDateTime(reviewedAt.UtcDateTime))
        {
            throw new BankingRuleException("An expired document cannot be verified.");
        }

        Status = verified ? KycDocumentStatus.Verified : KycDocumentStatus.Rejected;
        ReviewedBy = reviewerId;
        ReviewedAt = reviewedAt;
    }
}
