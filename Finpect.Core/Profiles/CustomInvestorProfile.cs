using System;
using System.Collections.Generic;
using Finpect.Core.Models;

namespace Finpect.Core.Profiles
{
    // Özel profil de diğer profillerle aynı soyut sınıftan türer.
    // Bu sayede mevcut Analyze metodu ve 100 üzerinden puanlama yeniden kullanılabilir.
    public sealed class CustomInvestorProfile : InvestorProfile
    {
        private readonly List<CustomCriterion> criteria;
        public override string Name => "Özel Kriterler";
        public override string Description => "Kullanıcının belirlediği finansal koşullar";

        public CustomInvestorProfile(IEnumerable<CustomCriterion> customCriteria)
        {
            ArgumentNullException.ThrowIfNull(customCriteria);
            criteria = new List<CustomCriterion>(customCriteria);
            if (criteria.Count == 0)
                throw new ArgumentException("En az bir özel kriter gerekli.", nameof(customCriteria));

            // Aynı koşulun tekrar eklenerek puanı yapay biçimde ağırlıklandırmasını engeller.
            var unique = new HashSet<(FinancialMetric, CriterionOperator, double)>();
            foreach (CustomCriterion criterion in criteria)
            {
                ArgumentNullException.ThrowIfNull(criterion);
                if (!unique.Add((criterion.Metric, criterion.Operator, criterion.Threshold)))
                    throw new ArgumentException("Aynı özel kriter birden fazla eklenemez.", nameof(customCriteria));
            }
        }

        public override List<CriterionResult> Evaluate(Company company)
        {
            ArgumentNullException.ThrowIfNull(company);
            var results = new List<CriterionResult>();
            foreach (CustomCriterion criterion in criteria)
                results.Add(criterion.Evaluate(company));
            return results;
        }
    }
}
