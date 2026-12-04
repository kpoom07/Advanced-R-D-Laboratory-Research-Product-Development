#nullable enable
using System;
using System.Collections.Generic;

namespace AdvancedRDLab.Models
{
    /// <summary>
    /// Built-in 5-question multiple-choice exam bank for each of the 5 Researcher University Courses.
    /// All question & option strings are localized in EN & TH via Locales/*.json.
    /// </summary>
    public static class ExamQuestionBank
    {
        private static readonly Dictionary<string, ExamQuestion[]> Bank = new(StringComparer.OrdinalIgnoreCase)
        {
            ["rd_foundations"] = new[]
            {
                Q("rd_foundations", 1, 1),
                Q("rd_foundations", 2, 2),
                Q("rd_foundations", 3, 0),
                Q("rd_foundations", 4, 2),
                Q("rd_foundations", 5, 1)
            },
            ["rd_materials_proto"] = new[]
            {
                Q("rd_materials_proto", 1, 2),
                Q("rd_materials_proto", 2, 0),
                Q("rd_materials_proto", 3, 1),
                Q("rd_materials_proto", 4, 2),
                Q("rd_materials_proto", 5, 0)
            },
            ["rd_product_eng"] = new[]
            {
                Q("rd_product_eng", 1, 1),
                Q("rd_product_eng", 2, 2),
                Q("rd_product_eng", 3, 0),
                Q("rd_product_eng", 4, 1),
                Q("rd_product_eng", 5, 2)
            },
            ["rd_market_intel"] = new[]
            {
                Q("rd_market_intel", 1, 0),
                Q("rd_market_intel", 2, 1),
                Q("rd_market_intel", 3, 2),
                Q("rd_market_intel", 4, 0),
                Q("rd_market_intel", 5, 1)
            },
            ["rd_phd_leadership"] = new[]
            {
                Q("rd_phd_leadership", 1, 2),
                Q("rd_phd_leadership", 2, 1),
                Q("rd_phd_leadership", 3, 0),
                Q("rd_phd_leadership", 4, 2),
                Q("rd_phd_leadership", 5, 1)
            }
        };

        private static ExamQuestion Q(string courseId, int num, int correctIndex)
        {
            string prefix = $"ardl.uni.exam.{courseId}.q{num}";
            return new ExamQuestion
            {
                QuestionKey = prefix,
                OptionKeys = new[]
                {
                    $"{prefix}.a",
                    $"{prefix}.b",
                    $"{prefix}.c"
                },
                CorrectIndex = correctIndex
            };
        }

        public static ExamQuestion[] GetQuestionsForCourse(string courseId)
        {
            if (Bank.TryGetValue(courseId, out var questions))
                return questions;
            return Bank["rd_foundations"];
        }
    }
}
