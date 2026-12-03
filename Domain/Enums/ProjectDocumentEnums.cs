namespace Domain.Enums;

public enum ProjectDocumentStatus { DRAFT, PENDING_SIGNATURE, SIGNED, CANCELLED, VOIDED }
public enum ProjectSowVersionStatus { DRAFT, PENDING_CONFIRMATION, CONFIRMED, CANCELLED, VOIDED }
public enum ProjectDocumentScope { WHOLE_PROJECT, SELECTED_PHASES }
public enum ProjectConfirmationMethod { SIGNED_DOCUMENT, EMAIL, OTHER }
public enum ProjectAcceptanceValueKind { TECHNICAL_ONLY, MONETARY }
public enum ProjectDocumentFileRole { DRAFT, SIGNED_COPY, CONFIRMATION_EVIDENCE, SUPPORTING }
public enum ProjectFinanceUpdateOrigin { MANUAL, ALLOCATION, ACCEPTANCE, CONTRACT, CORRECTION }
public enum FileAccessScope { SHARED, PROJECT_PRIVATE }
