START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127161952_AddFeedingSessions') THEN
    CREATE TABLE "FeedingSessions" (
        "Id" uuid NOT NULL,
        "BabyProfileId" integer NOT NULL,
        "StartedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        "ActiveSide" integer,
        "LastSide" integer NOT NULL,
        "SegmentStartedAt" timestamp with time zone,
        "LeftMilliseconds" bigint NOT NULL,
        "RightMilliseconds" bigint NOT NULL,
        "SpitUp" integer NOT NULL,
        "Notes" character varying(1000),
        "CreatedByUserId" text NOT NULL,
        "Revision" integer NOT NULL,
        CONSTRAINT "PK_FeedingSessions" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_Feeding_Durations" CHECK ("LeftMilliseconds" >= 0 AND "RightMilliseconds" >= 0),
        CONSTRAINT "CK_Feeding_Timer" CHECK (("ActiveSide" IS NULL AND "SegmentStartedAt" IS NULL) OR ("ActiveSide" IS NOT NULL AND "SegmentStartedAt" IS NOT NULL AND "CompletedAt" IS NULL)),
        CONSTRAINT "FK_FeedingSessions_AspNetUsers_CreatedByUserId" FOREIGN KEY ("CreatedByUserId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_FeedingSessions_BabyProfiles_BabyProfileId" FOREIGN KEY ("BabyProfileId") REFERENCES "BabyProfiles" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127161952_AddFeedingSessions') THEN
    CREATE UNIQUE INDEX "IX_FeedingSessions_BabyProfileId" ON "FeedingSessions" ("BabyProfileId") WHERE "CompletedAt" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127161952_AddFeedingSessions') THEN
    CREATE INDEX "IX_FeedingSessions_BabyProfileId_StartedAt" ON "FeedingSessions" ("BabyProfileId", "StartedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127161952_AddFeedingSessions') THEN
    CREATE INDEX "IX_FeedingSessions_CreatedByUserId" ON "FeedingSessions" ("CreatedByUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127161952_AddFeedingSessions') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261127161952_AddFeedingSessions', '10.0.8');
    END IF;
END $EF$;
COMMIT;

