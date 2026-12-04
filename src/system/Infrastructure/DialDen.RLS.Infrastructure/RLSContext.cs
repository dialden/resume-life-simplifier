using DialDen.RLS.Abstractions.Postings;
using DialDen.RLS.JobApplications;
using DialDen.RLS.Postings;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace DialDen.RLS.Infrastructure;

internal sealed class RLSContext(DbContextOptions<RLSContext> options) : DbContext(options)
{
    public DbSet<Posting> Postings => Set<Posting>();

    public DbSet<JobSitePublication> JobSitePublications => Set<JobSitePublication>();

    public DbSet<JobSite> JobSites => Set<JobSite>();
    public DbSet<Application> Applications => Set<Application>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddInboxStateEntity(entity => entity.ToTable("InboxState", "messaging"));
        modelBuilder.AddOutboxMessageEntity(entity => entity.ToTable("OutboxMessage", "messaging"));
        modelBuilder.AddOutboxStateEntity(entity => entity.ToTable("OutboxState", "messaging"));

        var posting = modelBuilder.Entity<Posting>();
        posting.ToTable("postings");
        posting.HasKey(entity => entity.Id);
        posting.Property(entity => entity.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();
        posting.Property(entity => entity.Title)
            .HasColumnName("title")
            .IsRequired()
            .IsConcurrencyToken();
        posting.Property(entity => entity.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .IsRequired()
            .IsConcurrencyToken();
        posting.Property(entity => entity.Description).HasColumnName("description").IsRequired().IsConcurrencyToken();
        posting.Property(entity => entity.RequiredEducation).HasColumnName("required_education").IsConcurrencyToken();
        posting.Ignore(entity => entity.LanguageRequirements);
        posting.OwnsMany(entity => entity.RequiredLanguages, language =>
        {
            language.ToTable("posting_language_requirements");
            language.WithOwner().HasForeignKey("posting_id");
            language.Property<int>("id").HasColumnName("id").UseIdentityByDefaultColumn();
            language.HasKey("id");
            language.Property(entity => entity.Position).HasColumnName("position");
            language.Property(entity => entity.Language).HasColumnName("language").HasConversion<string>();
            language.Property(entity => entity.Skill).HasColumnName("skill").HasConversion<string>();
            language.Property(entity => entity.Proficiency).HasColumnName("proficiency").HasConversion<string>();
        });
        posting.Navigation(entity => entity.RequiredLanguages)
            .HasField("_languageRequirements").UsePropertyAccessMode(PropertyAccessMode.Field);

        var publication = modelBuilder.Entity<JobSitePublication>();
        publication.ToTable("job_site_publications");
        publication.HasKey(entity => new { entity.PostingId, entity.JobSiteId });
        publication.Property(entity => entity.PostingId).HasColumnName("posting_id");
        publication.Property(entity => entity.JobSiteId).HasColumnName("job_site_id");
        publication.Property(entity => entity.Status).HasColumnName("status").HasConversion<string>();
        publication.Ignore(entity => entity.IsPending);
        publication.HasOne<Posting>()
            .WithMany()
            .HasForeignKey(entity => entity.PostingId)
            .OnDelete(DeleteBehavior.Cascade);

        var jobSite = modelBuilder.Entity<JobSite>();
        jobSite.ToTable("job_sites");
        jobSite.HasKey(entity => entity.Id);
        jobSite.Property(entity => entity.Id).HasColumnName("id");
        jobSite.Property(entity => entity.Name).HasColumnName("name").IsRequired();
        jobSite.Property<bool>("IsAvailable").HasColumnName("is_available");

        var application = modelBuilder.Entity<Application>();
        application.ToTable("applications");
        application.HasKey(entity => entity.Id);
        application.Property(entity => entity.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        application.Property(entity => entity.PostingId).HasColumnName("posting_id");
        application.Property(entity => entity.Name).HasColumnName("name").IsRequired();
        application.Property(entity => entity.Email).HasColumnName("email").IsRequired();
        application.Property(entity => entity.ResumeFileName).HasColumnName("resume_file_name").IsRequired();
        application.Property(entity => entity.Resume).HasColumnName("resume").IsRequired();
        application.Property(entity => entity.Source).HasColumnName("source").IsRequired();
        application.Property(entity => entity.ReferralJobSiteId).HasColumnName("referral_job_site_id");
        application.Property(entity => entity.Status).HasColumnName("status")
            .HasConversion<string>().IsConcurrencyToken();
        application.Property(entity => entity.ReviewVersion).HasColumnName("review_version").IsConcurrencyToken();
        application.OwnsOne(entity => entity.EducationAssessment, assessment =>
        {
            assessment.Property(value => value.OriginalMet).HasColumnName("education_original_met");
            assessment.Property(value => value.Confidence).HasColumnName("education_confidence");
            assessment.Property(value => value.Evidence).HasColumnName("education_evidence");
            assessment.Property(value => value.EvidenceEntry).HasColumnName("education_evidence_entry");
            assessment.Property(value => value.OverrideMet).HasColumnName("education_override_met");
            assessment.Property(value => value.Note).HasColumnName("education_note");
            assessment.Ignore(value => value.ReviewGroup);
        });
        application.Ignore(entity => entity.HasExtractedInformation);
        application.Ignore(entity => entity.ReviewGroup);
        application.Ignore(entity => entity.ExtractedContacts);
        application.Ignore(entity => entity.ExtractedEducation);
        application.Ignore(entity => entity.ExtractedLanguages);
        application.Property(entity => entity.ExtractedName).HasColumnName("extracted_name");
        application.Property(entity => entity.ExtractedEmail).HasColumnName("extracted_email");
        application.Property(entity => entity.ExtractedPhoneNumber).HasColumnName("extracted_phone_number");
        application.Property(entity => entity.ExtractedPostalAddress).HasColumnName("extracted_postal_address");
        application.Property(entity => entity.ExtractedLinkedInUrl).HasColumnName("extracted_linkedin_url");
        application.OwnsMany(entity => entity.EducationHistory, education =>
        {
            education.ToTable("application_education");
            education.WithOwner().HasForeignKey("application_id");
            education.Property<int>("id").HasColumnName("id").UseIdentityByDefaultColumn();
            education.HasKey("id");
            education.Property(entity => entity.Position).HasColumnName("position");
            education.Property(entity => entity.Institution).HasColumnName("institution");
            education.Property(entity => entity.Qualification).HasColumnName("qualification");
            education.Property(entity => entity.StartDate).HasColumnName("start_date");
            education.Property(entity => entity.EndDate).HasColumnName("end_date");
        });
        application.Navigation(entity => entity.EducationHistory)
            .HasField("_educationHistory").UsePropertyAccessMode(PropertyAccessMode.Field);
        application.OwnsMany(entity => entity.LanguageHistory, language =>
        {
            language.ToTable("application_languages");
            language.WithOwner().HasForeignKey("application_id");
            language.Property<int>("id").HasColumnName("id").UseIdentityByDefaultColumn();
            language.HasKey("id");
            language.Property(entity => entity.Position).HasColumnName("position");
            language.Property(entity => entity.Language).HasColumnName("language").IsRequired();
            language.Property(entity => entity.Proficiency).HasColumnName("proficiency").HasConversion<string>();
            language.Property(entity => entity.Skill).HasColumnName("skill").HasConversion<string>();
            language.Property(entity => entity.OriginalProficiency).HasColumnName("original_proficiency");
        });
        application.Navigation(entity => entity.LanguageHistory)
            .HasField("_languageHistory").UsePropertyAccessMode(PropertyAccessMode.Field);
        application.OwnsMany(entity => entity.LanguageAssessments, assessment =>
        {
            assessment.ToTable("application_language_assessments");
            assessment.WithOwner().HasForeignKey("application_id");
            assessment.Property<int>("id").HasColumnName("id").UseIdentityByDefaultColumn();
            assessment.HasKey("id");
            assessment.Property(value => value.Language).HasColumnName("language").HasConversion<string>();
            assessment.Property(value => value.Skill).HasColumnName("skill").HasConversion<string>();
            assessment.Property(value => value.RequiredProficiency).HasColumnName("required_proficiency").HasConversion<string>();
            assessment.Property(value => value.OriginalMet).HasColumnName("original_met");
            assessment.Property(value => value.Confidence).HasColumnName("confidence");
            assessment.Property(value => value.EvidenceIndex).HasColumnName("evidence_index");
            assessment.Property(value => value.OverrideMet).HasColumnName("override_met");
            assessment.Property(value => value.Note).HasColumnName("note");
            assessment.Ignore(value => value.EffectiveMet);
        });
        application.Navigation(entity => entity.LanguageAssessments)
            .HasField("_languageAssessments").UsePropertyAccessMode(PropertyAccessMode.Field);
        application.HasOne<Posting>().WithMany().HasForeignKey(entity => entity.PostingId);
    }
}
