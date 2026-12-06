CREATE UNIQUE INDEX UX_City_ExternalCityId ON dbo.City(ExternalCityId) WHERE ExternalCityId IS NOT NULL;
CREATE UNIQUE INDEX UX_Country_Alpha2Code ON dbo.Country(Alpha2Code) WHERE Alpha2Code IS NOT NULL;
